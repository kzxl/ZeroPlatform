using System;
using System.IO;
using System.Text;
using Xunit;
using ZeroLlm.Core.Format;
using ZeroLlm.Core.Memory;
using ZeroLlm.Core.Sampling;

namespace ZeroLlm.Tests
{
    public class LlmBoundaryAndKvCacheTests
    {
        // =================================================================
        // PagedKvCache: allocation / capacity / eviction / reuse
        // =================================================================

        private static float[] Filled(int length, float value)
        {
            var data = new float[length];
            for (int i = 0; i < data.Length; i++) data[i] = value;
            return data;
        }

        [Theory]
        [InlineData(0, 4)]
        [InlineData(-1, 4)]
        [InlineData(4, 0)]
        [InlineData(4, -1)]
        public void PagedKvCache_NonPositiveBlockCountOrSize_Throws(int totalBlocks, int blockSize)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PagedKvCache(totalBlocks, blockSize, 1, 1, 4));
        }

        [Fact]
        public void PagedKvCache_AllocatesNewBlockOnlyWhenCrossingBlockBoundary()
        {
            const int total = 4, blockSize = 4, dim = 2;
            using var cache = new PagedKvCache(total, blockSize, layerCount: 1, kvHeadCount: 1, headDim: dim);
            var kv = new float[dim];

            for (int t = 0; t < blockSize; t++)
            {
                cache.AppendToken(1, 0, kv, kv);
            }

            Assert.Equal(blockSize, cache.GetSequenceLength(1));
            Assert.Equal(total - 1, cache.FreeBlockCount);

            cache.AppendToken(1, 0, kv, kv); // token #5 -> second block
            Assert.Equal(blockSize + 1, cache.GetSequenceLength(1));
            Assert.Equal(total - 2, cache.FreeBlockCount);
        }

        [Fact]
        public void PagedKvCache_NonFinalLayerAppend_DoesNotAdvanceSequenceLength()
        {
            using var cache = new PagedKvCache(2, 4, layerCount: 3, kvHeadCount: 1, headDim: 2);
            var kv = new float[2];

            cache.AppendToken(7, 0, kv, kv);
            cache.AppendToken(7, 1, kv, kv);
            Assert.Equal(0, cache.GetSequenceLength(7));
            Assert.Equal(1, cache.FreeBlockCount); // block already reserved on first layer write

            cache.AppendToken(7, 2, kv, kv);
            Assert.Equal(1, cache.GetSequenceLength(7));
        }

        [Fact]
        public void PagedKvCache_Exhaustion_ThrowsAndPreservesExistingState()
        {
            const int total = 2, blockSize = 2, dim = 2;
            using var cache = new PagedKvCache(total, blockSize, 1, 1, dim);

            for (int t = 0; t < total * blockSize; t++)
            {
                cache.AppendToken(1, 0, Filled(dim, t + 1), Filled(dim, -(t + 1)));
            }

            Assert.Equal(0, cache.FreeBlockCount);

            var ex = Assert.Throws<InvalidOperationException>(
                () => cache.AppendToken(1, 0, Filled(dim, 99), Filled(dim, 99)));
            Assert.Contains("exhausted", ex.Message, StringComparison.OrdinalIgnoreCase);

            // A different sequence also cannot allocate.
            Assert.Throws<InvalidOperationException>(
                () => cache.AppendToken(2, 0, Filled(dim, 1), Filled(dim, 1)));

            // Failed append must not advance length or corrupt stored data.
            Assert.Equal(total * blockSize, cache.GetSequenceLength(1));
            Assert.Equal(4f, cache.GetKey(1, 0, 3)[0]);
            Assert.Equal(-4f, cache.GetValue(1, 0, 3)[0]);
        }

        [Fact]
        public void PagedKvCache_FreeSequence_ReturnsBlocks_AndReusedBlocksAreZeroed()
        {
            const int total = 2, blockSize = 2, dim = 3;
            using var cache = new PagedKvCache(total, blockSize, 1, 1, dim);

            for (int t = 0; t < total * blockSize; t++)
            {
                cache.AppendToken(1, 0, Filled(dim, 42f), Filled(dim, 42f));
            }

            cache.FreeSequence(1);
            Assert.Equal(total, cache.FreeBlockCount);
            Assert.Equal(0, cache.GetSequenceLength(1));

            // Reuse: a new sequence gets a recycled block. Slot 1 is allocated but not yet written,
            // so it must read back as zeros (no stale data leaking across sequences).
            cache.AppendToken(2, 0, Filled(dim, 7f), Filled(dim, 7f));
            Assert.Equal(total - 1, cache.FreeBlockCount);
            Assert.Equal(7f, cache.GetKey(2, 0, 0)[0]);

            var staleKey = cache.GetKey(2, 0, 1);
            var staleVal = cache.GetValue(2, 0, 1);
            for (int i = 0; i < dim; i++)
            {
                Assert.Equal(0f, staleKey[i]);
                Assert.Equal(0f, staleVal[i]);
            }

            // Fill to full capacity again after reuse.
            for (int t = 1; t < total * blockSize; t++)
            {
                cache.AppendToken(2, 0, Filled(dim, 1f), Filled(dim, 1f));
            }
            Assert.Equal(0, cache.FreeBlockCount);
        }

        [Fact]
        public void PagedKvCache_FreeingOneSequence_LeavesOtherSequenceIntact()
        {
            const int dim = 2;
            using var cache = new PagedKvCache(4, 2, 1, 1, dim);

            for (int t = 0; t < 3; t++)
            {
                cache.AppendToken(10, 0, Filled(dim, 100 + t), Filled(dim, 100 + t));
                cache.AppendToken(20, 0, Filled(dim, 200 + t), Filled(dim, 200 + t));
            }

            Assert.Equal(0, cache.FreeBlockCount); // 2 blocks per sequence

            cache.FreeSequence(10);
            Assert.Equal(2, cache.FreeBlockCount);

            Assert.Equal(3, cache.GetSequenceLength(20));
            for (int t = 0; t < 3; t++)
            {
                Assert.Equal(200f + t, cache.GetKey(20, 0, t)[0]);
                Assert.Equal(200f + t, cache.GetValue(20, 0, t)[0]);
            }
        }

        [Fact]
        public void PagedKvCache_FreeUnknownOrAlreadyFreedSequence_IsNoOp()
        {
            using var cache = new PagedKvCache(3, 2, 1, 1, 2);
            var kv = new float[2];
            cache.AppendToken(1, 0, kv, kv);

            cache.FreeSequence(12345);
            Assert.Equal(2, cache.FreeBlockCount);

            cache.FreeSequence(1);
            cache.FreeSequence(1);
            Assert.Equal(3, cache.FreeBlockCount);
        }

        [Fact]
        public void PagedKvCache_AppendTokenAt_SparsePrefill_AllocatesThroughTargetBlock_AndNeverShrinksLength()
        {
            const int dim = 2;
            using var cache = new PagedKvCache(4, 4, 1, 1, dim);

            cache.AppendTokenAt(5, 0, tokenIdx: 9, Filled(dim, 9f), Filled(dim, 9f));
            Assert.Equal(10, cache.GetSequenceLength(5));
            Assert.Equal(1, cache.FreeBlockCount); // ceil(10 / 4) = 3 blocks

            cache.AppendTokenAt(5, 0, tokenIdx: 2, Filled(dim, 2f), Filled(dim, 2f));
            Assert.Equal(10, cache.GetSequenceLength(5));
            Assert.Equal(2f, cache.GetKey(5, 0, 2)[0]);
            Assert.Equal(9f, cache.GetKey(5, 0, 9)[0]);

            // Target beyond remaining capacity (needs blocks 0..4 = 5 > 4).
            Assert.Throws<InvalidOperationException>(
                () => cache.AppendTokenAt(6, 0, tokenIdx: 19, Filled(dim, 1f), Filled(dim, 1f)));
        }

        [Fact]
        public void PagedKvCache_UnknownSequence_GetKeyThrows_AndViewIsEmpty()
        {
            using var cache = new PagedKvCache(2, 2, 1, 1, 2);

            Assert.Throws<ArgumentException>(() => { cache.GetKey(404, 0, 0); });
            Assert.Throws<ArgumentException>(() => { cache.GetValue(404, 0, 0); });
            Assert.Equal(0, cache.GetSequenceView(404, 0).SequenceLength);
            Assert.Equal(0, cache.GetSequenceView(404, 0, 16).SequenceLength);
            Assert.Equal(0, cache.GetSequenceLength(404));
        }

        [Fact]
        public void PagedKvCache_SequenceView_SpansBlockBoundary()
        {
            const int dim = 2;
            using var cache = new PagedKvCache(3, 2, 1, 1, dim);

            for (int t = 0; t < 5; t++)
            {
                cache.AppendToken(1, 0, Filled(dim, t), Filled(dim, -t));
            }

            var view = cache.GetSequenceView(1, 0);
            Assert.Equal(5, view.SequenceLength);
            for (int t = 0; t < 5; t++)
            {
                Assert.Equal((float)t, view.GetKeySpan(t)[0]);
                Assert.Equal((float)-t, view.GetValueSpan(t)[0]);
            }
        }

        [Fact]
        public void PagedKvCache_Dispose_ReleasesAllBlocks()
        {
            var cache = new PagedKvCache(3, 2, 1, 1, 2);
            var kv = new float[2];
            for (int t = 0; t < 6; t++) cache.AppendToken(1, 0, kv, kv);
            Assert.Equal(0, cache.FreeBlockCount);

            cache.Dispose();

            Assert.Equal(3, cache.FreeBlockCount);
            Assert.Equal(0, cache.GetSequenceLength(1));
        }

        // =================================================================
        // LlmSampler edge cases
        // =================================================================

        private static readonly float[] BaseLogits = { 0.5f, 2.0f, 1.5f, -3.0f, 1.9f };

        [Theory]
        [InlineData(0.0f)]
        [InlineData(0.001f)]
        [InlineData(-1.0f)]
        public void Sampler_TemperatureAtOrBelowGreedyThreshold_ReturnsArgMax_WithoutMutatingLogits(float temperature)
        {
            var logits = (float[])BaseLogits.Clone();
            var config = new SamplingConfig { Temperature = temperature, TopK = 0, TopP = 1.0f, RepetitionPenalty = 1.0f };

            for (int seed = 0; seed < 20; seed++)
            {
                Assert.Equal(1, LlmSampler.Sample(logits, ReadOnlySpan<int>.Empty, config, new Random(seed)));
            }

            Assert.Equal(BaseLogits, logits);
        }

        [Fact]
        public void Sampler_Greedy_TieBreaksToLowestIndex_AndHandlesAllNegativeLogits()
        {
            float[] tie = { 1.0f, 4.0f, 4.0f, 4.0f };
            Assert.Equal(1, LlmSampler.Sample(tie, ReadOnlySpan<int>.Empty, SamplingConfig.Greedy));

            float[] negatives = { -9.0f, -1.5f, -7.0f, -1.6f };
            Assert.Equal(1, LlmSampler.Sample(negatives, ReadOnlySpan<int>.Empty, SamplingConfig.Greedy));

            float[] single = { -42.0f };
            Assert.Equal(0, LlmSampler.Sample(single, ReadOnlySpan<int>.Empty, SamplingConfig.Greedy));
        }

        [Fact]
        public void Sampler_TopK1_IsGreedyEvenAtHighTemperature()
        {
            var config = new SamplingConfig { Temperature = 5.0f, TopK = 1, TopP = 1.0f, RepetitionPenalty = 1.0f };

            for (int seed = 0; seed < 50; seed++)
            {
                var logits = (float[])BaseLogits.Clone();
                Assert.Equal(1, LlmSampler.Sample(logits, ReadOnlySpan<int>.Empty, config, new Random(seed)));
            }
        }

        [Theory]
        [InlineData(0.0f)]
        [InlineData(1e-6f)]
        public void Sampler_TopPAtLowerBound_KeepsOnlyMostProbableToken(float topP)
        {
            var config = new SamplingConfig { Temperature = 1.0f, TopK = 0, TopP = topP, RepetitionPenalty = 1.0f };

            for (int seed = 0; seed < 50; seed++)
            {
                var logits = (float[])BaseLogits.Clone();
                Assert.Equal(1, LlmSampler.Sample(logits, ReadOnlySpan<int>.Empty, config, new Random(seed)));
            }
        }

        [Theory]
        [InlineData(1.0f)]
        [InlineData(5.0f)]
        public void Sampler_TopPAtOrAboveUpperBound_KeepsFullDistribution(float topP)
        {
            var config = new SamplingConfig { Temperature = 1.0f, TopK = 0, TopP = topP, RepetitionPenalty = 1.0f };
            var hits = new int[4];
            var rng = new Random(1234);

            for (int i = 0; i < 400; i++)
            {
                var logits = new float[4]; // uniform distribution
                int idx = LlmSampler.Sample(logits, ReadOnlySpan<int>.Empty, config, rng);
                Assert.InRange(idx, 0, 3);
                hits[idx]++;
            }

            Assert.All(hits, h => Assert.True(h > 0, "Every token of a uniform distribution must be reachable when TopP >= 1."));
        }

        [Fact]
        public void Sampler_TopKTruncation_NeverReturnsTokenOutsideTopK()
        {
            var config = new SamplingConfig { Temperature = 2.0f, TopK = 2, TopP = 1.0f, RepetitionPenalty = 1.0f };
            var rng = new Random(99);

            for (int i = 0; i < 200; i++)
            {
                var logits = (float[])BaseLogits.Clone();
                int idx = LlmSampler.Sample(logits, ReadOnlySpan<int>.Empty, config, rng);
                Assert.Contains(idx, new[] { 1, 4 }); // two largest logits: 2.0 (idx 1), 1.9 (idx 4)
            }
        }

        [Fact]
        public void Sampler_SameSeed_ProducesIdenticalSequence()
        {
            var config = new SamplingConfig { Temperature = 1.2f, TopK = 0, TopP = 1.0f, RepetitionPenalty = 1.0f };

            int[] Run(int seed)
            {
                var rng = new Random(seed);
                var picks = new int[64];
                for (int i = 0; i < picks.Length; i++)
                {
                    var logits = (float[])BaseLogits.Clone();
                    picks[i] = LlmSampler.Sample(logits, ReadOnlySpan<int>.Empty, config, rng);
                }
                return picks;
            }

            Assert.Equal(Run(2026), Run(2026));
        }

        [Fact]
        public void Sampler_EmptyLogits_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => LlmSampler.Sample(Span<float>.Empty, ReadOnlySpan<int>.Empty, SamplingConfig.Greedy));
        }

        [Fact]
        public void Sampler_RepetitionPenalty_IgnoresOutOfRangePastTokens()
        {
            float[] logits = { 1.0f, 3.0f, 2.0f };
            var config = new SamplingConfig { Temperature = 0.0f, RepetitionPenalty = 2.0f };

            int idx = LlmSampler.Sample(logits, new[] { -1, 3, int.MaxValue, int.MinValue }, config);

            Assert.Equal(1, idx);
            Assert.Equal(new[] { 1.0f, 3.0f, 2.0f }, logits);
        }

        // =================================================================
        // GGUF parser rejection: invalid magic & truncated headers
        // =================================================================

        private static byte[] BuildHeader(uint magic, uint version, ulong tensorCount = 0, ulong metadataCount = 0)
        {
            using var ms = new MemoryStream();
            using (var bw = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true))
            {
                bw.Write(magic);
                bw.Write(version);
                bw.Write(tensorCount);
                bw.Write(metadataCount);
            }
            return ms.ToArray();
        }

        [Theory]
        [InlineData(0x00000000u)]
        [InlineData(0x4C4D4747u)] // 'GGML'
        [InlineData(0x47475546u)] // 'GGUF' byte-swapped (big-endian)
        [InlineData(0xFFFFFFFFu)]
        public void Gguf_InvalidMagic_ThrowsInvalidDataException(uint magic)
        {
            using var ms = new MemoryStream(BuildHeader(magic, 3));

            var ex = Assert.Throws<InvalidDataException>(() => GgufReader.FromStream(ms));
            Assert.Contains("magic", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Theory]
        [InlineData(0u)]
        [InlineData(1u)]
        [InlineData(4u)]
        public void Gguf_UnsupportedVersion_ThrowsNotSupportedException(uint version)
        {
            using var ms = new MemoryStream(BuildHeader(GgufReader.GgufMagic, version));

            Assert.Throws<NotSupportedException>(() => GgufReader.FromStream(ms));
        }

        [Fact]
        public void Gguf_NullStream_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => GgufReader.FromStream(null!));
        }

        [Fact]
        public void Gguf_EveryTruncatedHeaderPrefix_ThrowsEndOfStream_AndFullHeaderParses()
        {
            const string key = "general.architecture";
            const string value = "llama";
            const string tensorName = "w";
            var dims = new ulong[] { 4, 2 };

            var writer = new GgufWriter();
            writer.AddMetadata(key, value);
            writer.AddTensor(tensorName, dims, GgufTensorType.F32, new byte[32]);

            byte[] full;
            using (var ms = new MemoryStream())
            {
                writer.WriteTo(ms);
                full = ms.ToArray();
            }

            // Exact end of header + metadata + tensor-info section (before alignment padding).
            int headerEnd =
                4 + 4 + 8 + 8 +                                                   // magic, version, tensor count, metadata count
                8 + Encoding.UTF8.GetByteCount(key) + 4 + 8 + Encoding.UTF8.GetByteCount(value) + // KV pair
                8 + Encoding.UTF8.GetByteCount(tensorName) + 4 + 8 * dims.Length + 4 + 8;         // tensor info

            using (var ms = new MemoryStream(full))
            {
                var reader = GgufReader.FromStream(ms);
                Assert.Equal("llama", reader.Metadata.Architecture);
                Assert.Single(reader.Tensors);
                Assert.Equal((long)((headerEnd + 31) / 32 * 32), reader.TensorDataOffset); // cross-checks headerEnd arithmetic
            }

            for (int len = 0; len < headerEnd; len++)
            {
                using var truncated = new MemoryStream(full, 0, len);
                var ex = Record.Exception(() => GgufReader.FromStream(truncated));
                Assert.True(ex is EndOfStreamException,
                    $"Prefix length {len}/{headerEnd} should throw EndOfStreamException but got {ex?.GetType().Name ?? "no exception"}.");
            }

            // A prefix ending exactly at the header boundary contains all parsed fields and succeeds.
            using (var exact = new MemoryStream(full, 0, headerEnd))
            {
                var reader = GgufReader.FromStream(exact);
                Assert.Equal((ulong)1, reader.TensorCount);
                Assert.Equal(tensorName, reader.Tensors[0].Name);
            }
        }

        [Fact]
        public void Gguf_MetadataCountLargerThanPayload_ThrowsEndOfStream()
        {
            using var ms = new MemoryStream(BuildHeader(GgufReader.GgufMagic, 3, tensorCount: 0, metadataCount: ulong.MaxValue));

            Assert.Throws<EndOfStreamException>(() => GgufReader.FromStream(ms));
        }

        [Fact]
        public void Gguf_StringLengthAboveInt32Max_ThrowsInvalidDataException()
        {
            using var ms = new MemoryStream();
            using (var bw = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true))
            {
                bw.Write(BuildHeader(GgufReader.GgufMagic, 3, tensorCount: 0, metadataCount: 1));
                bw.Write(ulong.MaxValue); // key length
            }
            ms.Position = 0;

            Assert.Throws<InvalidDataException>(() => GgufReader.FromStream(ms));
        }

        [Fact]
        public void Gguf_UnknownMetadataValueType_ThrowsNotSupportedException()
        {
            using var ms = new MemoryStream();
            using (var bw = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true))
            {
                bw.Write(BuildHeader(GgufReader.GgufMagic, 3, tensorCount: 0, metadataCount: 1));
                byte[] keyBytes = Encoding.UTF8.GetBytes("k");
                bw.Write((ulong)keyBytes.Length);
                bw.Write(keyBytes);
                bw.Write(999u); // undefined GgufMetadataValueType
                bw.Write(0u);
            }
            ms.Position = 0;

            Assert.Throws<NotSupportedException>(() => GgufReader.FromStream(ms));
        }
    }
}
