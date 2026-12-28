using System;
using System.Threading;
using Xunit;
using ZeroCompute.Core;
using ZeroCompute.Core.Blas;
using ZeroCompute.Core.Context;
using ZeroCompute.Core.Cpu;
using ZeroTensor.Core;

namespace ZeroCompute.Tests
{
    /// <summary>
    /// Deterministic, headless CPU-backend tests. No GPU is required: every kernel runs through
    /// <see cref="ComputeBackend.CpuParallel"/> or <see cref="BlasEngine"/> directly and is compared
    /// against a naive double-precision scalar reference on odd / non-power-of-two shapes.
    /// </summary>
    public class CpuFallbackAndDisposalTests
    {
        private const float Tolerance = 1e-4f;

        #region GEMM

        [Theory]
        [InlineData(1, 1, 1)]
        [InlineData(7, 13, 5)]
        [InlineData(3, 1, 9)]
        [InlineData(67, 19, 37)]
        public void CpuDevice_Gemm_MatchesScalarReference(int m, int k, int n)
        {
            using var device = new ComputeDevice(ComputeBackend.CpuParallel);
            Assert.Null(device.D3D11Context);
            Assert.False(device.IsHardwareAccelerated);

            var a = RandomMatrix(m, k, seed: 11 + m);
            var b = RandomMatrix(k, n, seed: 23 + n);
            var expected = NaiveGemm(a, b);

            var actual = device.Gemm(a, b);

            AssertClose(expected, actual, ScaledTolerance(k));
        }

        [Fact]
        public void BlasEngine_Gemm_AlphaBeta_MatchesScalarReference()
        {
            const int m = 7, k = 13, n = 5;
            var a = RandomMatrix(m, k, seed: 1);
            var b = RandomMatrix(k, n, seed: 2);
            var ab = NaiveGemm(a, b);

            var c = Tensor.Full(0.25f, m, n);
            BlasEngine.Gemm(a, b, c, alpha: 1.5f, beta: 2.0f);

            for (int i = 0; i < m; i++)
            for (int j = 0; j < n; j++)
            {
                float expected = 1.5f * ab[i, j] + 2.0f * 0.25f;
                Assert.True(Math.Abs(expected - c[i, j]) <= ScaledTolerance(k), $"[{i},{j}] expected {expected}, actual {c[i, j]}");
            }

            // beta = 0 must overwrite stale output rather than accumulate.
            var stale = Tensor.Full(1000f, m, n);
            BlasEngine.Gemm(a, b, stale, alpha: 1f, beta: 0f);
            AssertClose(ab, stale, ScaledTolerance(k));
        }

        [Fact]
        public void BlasEngine_Gemm_SpanOverload_MatchesTensorOverload()
        {
            const int m = 7, k = 13, n = 5;
            var a = RandomMatrix(m, k, seed: 3);
            var b = RandomMatrix(k, n, seed: 4);

            var cSpan = new float[m * n];
            BlasEngine.Gemm(a.ToArray(), b.ToArray(), cSpan, m, k, n);

            var expected = NaiveGemm(a, b).ToArray();
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.True(Math.Abs(expected[i] - cSpan[i]) <= ScaledTolerance(k));
            }
        }

        [Fact]
        public void BlasEngine_Gemm_ShapeMismatch_Throws()
        {
            var a = new Tensor<float>(7, 13);
            var b = new Tensor<float>(12, 5);
            var c = new Tensor<float>(7, 5);
            Assert.Throws<ArgumentException>(() => BlasEngine.Gemm(a, b, c));

            var badC = new Tensor<float>(5, 7);
            Assert.Throws<ArgumentException>(() => BlasEngine.Gemm(a, new Tensor<float>(13, 5), badC));
        }

        [Fact]
        public void CpuDevice_HalfGemm_MatchesScalarReference()
        {
            const int m = 7, k = 13, n = 5;
            var aF = RandomMatrix(m, k, seed: 5);
            var bF = RandomMatrix(k, n, seed: 6);

            var aH = new Tensor<Half>(m, k);
            var bH = new Tensor<Half>(k, n);
            for (int i = 0; i < m; i++) for (int p = 0; p < k; p++) aH[i, p] = (Half)aF[i, p];
            for (int p = 0; p < k; p++) for (int j = 0; j < n; j++) bH[p, j] = (Half)bF[p, j];

            var cH = new Tensor<Half>(m, n);
            using var device = new ComputeDevice(ComputeBackend.CpuParallel);
            device.Gemm(aH, bH, cH);

            for (int i = 0; i < m; i++)
            for (int j = 0; j < n; j++)
            {
                double expected = 0;
                for (int p = 0; p < k; p++) expected += (double)(float)aH[i, p] * (float)bH[p, j];
                Assert.True(Math.Abs(expected - (float)cH[i, j]) <= 1e-2, $"[{i},{j}] expected {expected}, actual {(float)cH[i, j]}");
            }
        }

        [Fact]
        public void CpuDevice_FusedGemm_BiasAndGelu_MatchesScalarReference()
        {
            const int m = 7, k = 13, n = 5;
            var a = RandomMatrix(m, k, seed: 7);
            var b = RandomMatrix(k, n, seed: 8);
            var bias = RandomVector(n, seed: 9);
            var c = new Tensor<float>(m, n);

            using var device = new ComputeDevice(ComputeBackend.CpuParallel);
            device.FusedGemm(a, b, bias, c, ComputeActivationType.GELU, alpha: 0.5f);

            var ab = NaiveGemm(a, b);
            for (int i = 0; i < m; i++)
            for (int j = 0; j < n; j++)
            {
                double x = 0.5 * ab[i, j] + bias[j];
                double gelu = 0.5 * x * (1.0 + Math.Tanh(0.7978845608 * (x + 0.044715 * x * x * x)));
                Assert.True(Math.Abs(gelu - c[i, j]) <= ScaledTolerance(k), $"[{i},{j}] expected {gelu}, actual {c[i, j]}");
            }
        }

        #endregion

        #region Quantized GEMM

        [Theory]
        [InlineData(1, 1, 1)]
        [InlineData(7, 13, 5)]
        public void CpuDevice_GemmInt8_WithZeroPoints_MatchesScalarReference(int m, int k, int n)
        {
            var a = RandomMatrix(m, k, seed: 31);
            var w = new Tensor<sbyte>(k, n);
            var rng = new Random(32);
            for (int p = 0; p < k; p++) for (int j = 0; j < n; j++) w[p, j] = (sbyte)rng.Next(-128, 128);

            var scales = new Tensor<float>(n);
            var zp = new Tensor<float>(n);
            for (int j = 0; j < n; j++)
            {
                scales[j] = 0.01f + 0.005f * j;
                zp[j] = j % 3 - 1;
            }

            var c = new Tensor<float>(m, n);
            using var device = new ComputeDevice(ComputeBackend.CpuParallel);
            device.GemmInt8(a, w, scales, c, zp);

            for (int i = 0; i < m; i++)
            for (int j = 0; j < n; j++)
            {
                double acc = 0;
                for (int p = 0; p < k; p++) acc += a[i, p] * ((double)w[p, j] - zp[j]);
                double expected = acc * scales[j];
                Assert.True(Math.Abs(expected - c[i, j]) <= 1e-3, $"[{i},{j}] expected {expected}, actual {c[i, j]}");
            }
        }

        [Theory]
        [InlineData(1, 1, 1)]
        [InlineData(7, 13, 5)]
        [InlineData(3, 8, 9)]
        public void CpuDevice_GemmInt4_OddK_MatchesScalarReference(int m, int k, int n)
        {
            var a = RandomMatrix(m, k, seed: 41);
            int packedK = (k + 1) / 2;

            // Logical 4-bit weights [k, n], packed low nibble = row 2l, high nibble = row 2l+1.
            var logical = new int[k, n];
            var rng = new Random(42);
            for (int p = 0; p < k; p++) for (int j = 0; j < n; j++) logical[p, j] = rng.Next(0, 16);

            var packed = new Tensor<byte>(packedK, n);
            for (int l = 0; l < packedK; l++)
            for (int j = 0; j < n; j++)
            {
                int lo = logical[2 * l, j];
                int hi = 2 * l + 1 < k ? logical[2 * l + 1, j] : 0;
                packed[l, j] = (byte)(lo | (hi << 4));
            }

            var scales = Tensor.Full(0.125f, n);
            var zp = Tensor.Full(8f, n);
            var c = new Tensor<float>(m, n);

            using var device = new ComputeDevice(ComputeBackend.CpuParallel);
            device.GemmInt4(a, packed, scales, c, zp);

            for (int i = 0; i < m; i++)
            for (int j = 0; j < n; j++)
            {
                double acc = 0;
                for (int p = 0; p < k; p++) acc += a[i, p] * (logical[p, j] - 8.0);
                double expected = acc * 0.125;
                Assert.True(Math.Abs(expected - c[i, j]) <= 1e-3, $"[{i},{j}] expected {expected}, actual {c[i, j]}");
            }
        }

        [Fact]
        public void GemmInt4_PackedDimensionMismatch_Throws()
        {
            var a = new Tensor<float>(2, 7);
            var badPacked = new Tensor<byte>(3, 4); // expected (7 + 1) / 2 = 4 rows
            var scales = Tensor.Full(1f, 4);
            var c = new Tensor<float>(2, 4);
            Assert.Throws<ArgumentException>(() => BlasEngine.GemmInt4(a, badPacked, scales, c));
        }

        #endregion

        #region Scaled Dot-Product Attention

        [Theory]
        [InlineData(1, 1, 1, 1, false)]
        [InlineData(2, 5, 7, 3, false)]
        [InlineData(3, 7, 7, 13, true)]
        [InlineData(1, 6, 6, 5, true)]
        public void CpuDevice_Sdpa_MatchesNaiveSoftmaxReference(int batch, int seqQ, int seqK, int d, bool causal)
        {
            var q = RandomTensor(new[] { batch, seqQ, d }, seed: 51);
            var k = RandomTensor(new[] { batch, seqK, d }, seed: 52);
            var v = RandomTensor(new[] { batch, seqK, d }, seed: 53);
            var output = new Tensor<float>(batch, seqQ, d);

            using var device = new ComputeDevice(ComputeBackend.CpuParallel);
            device.ScaledDotProductAttention(q, k, v, output, scale: null, isCausal: causal);

            double scale = 1.0 / Math.Sqrt(d);
            for (int bi = 0; bi < batch; bi++)
            for (int i = 0; i < seqQ; i++)
            {
                int limit = causal ? Math.Min(i + 1, seqK) : seqK;
                var scores = new double[limit];
                double max = double.NegativeInfinity;
                for (int j = 0; j < limit; j++)
                {
                    double dot = 0;
                    for (int e = 0; e < d; e++) dot += q[bi, i, e] * k[bi, j, e];
                    scores[j] = dot * scale;
                    max = Math.Max(max, scores[j]);
                }

                double denom = 0;
                for (int j = 0; j < limit; j++)
                {
                    scores[j] = Math.Exp(scores[j] - max);
                    denom += scores[j];
                }

                for (int e = 0; e < d; e++)
                {
                    double expected = 0;
                    for (int j = 0; j < limit; j++) expected += scores[j] / denom * v[bi, j, e];
                    Assert.True(Math.Abs(expected - output[bi, i, e]) <= Tolerance * 10, $"[{bi},{i},{e}] expected {expected}, actual {output[bi, i, e]}");
                }
            }
        }

        [Fact]
        public void Sdpa_CausalFirstQuery_EqualsFirstValueRow()
        {
            var q = RandomTensor(new[] { 1, 4, 3 }, seed: 61);
            var k = RandomTensor(new[] { 1, 4, 3 }, seed: 62);
            var v = RandomTensor(new[] { 1, 4, 3 }, seed: 63);
            var output = new Tensor<float>(1, 4, 3);

            BlasEngine.ScaledDotProductAttention(q, k, v, output, isCausal: true);

            for (int e = 0; e < 3; e++)
            {
                Assert.True(Math.Abs(v[0, 0, e] - output[0, 0, e]) <= Tolerance);
            }
        }

        #endregion

        #region Normalization

        [Theory]
        [InlineData(1, 1)]
        [InlineData(3, 13)]
        [InlineData(5, 7)]
        [InlineData(2, 37)]
        public void CpuDevice_RmsNorm_MatchesScalarReference(int rows, int hidden)
        {
            var x = RandomMatrix(rows, hidden, seed: 71 + hidden);
            var w = RandomVector(hidden, seed: 72);
            var output = new Tensor<float>(rows, hidden);
            const float eps = 1e-5f;

            using var device = new ComputeDevice(ComputeBackend.CpuParallel);
            device.RmsNorm(x, output, w, eps);

            for (int r = 0; r < rows; r++)
            {
                double sumSq = 0;
                for (int i = 0; i < hidden; i++) sumSq += (double)x[r, i] * x[r, i];
                double inv = 1.0 / Math.Sqrt(sumSq / hidden + eps);
                for (int i = 0; i < hidden; i++)
                {
                    double expected = x[r, i] * inv * w[i];
                    Assert.True(Math.Abs(expected - output[r, i]) <= Tolerance * 10, $"[{r},{i}] expected {expected}, actual {output[r, i]}");
                }
            }
        }

        [Theory]
        [InlineData(1, 1)]
        [InlineData(3, 13)]
        [InlineData(4, 9)]
        public void CpuDevice_LayerNorm_MatchesScalarReference(int rows, int hidden)
        {
            var x = RandomMatrix(rows, hidden, seed: 81 + hidden);
            var w = RandomVector(hidden, seed: 82);
            var bias = RandomVector(hidden, seed: 83);
            var output = new Tensor<float>(rows, hidden);
            const float eps = 1e-5f;

            using var device = new ComputeDevice(ComputeBackend.CpuParallel);
            device.LayerNorm(x, output, w, bias, eps);

            AssertLayerNorm(x, null, w, bias, eps, output);
        }

        [Theory]
        [InlineData(1, 1)]
        [InlineData(3, 13)]
        [InlineData(6, 11)]
        public void CpuDevice_FusedResidualRmsNorm_MatchesScalarReference(int rows, int hidden)
        {
            var x = RandomMatrix(rows, hidden, seed: 91);
            var res = RandomMatrix(rows, hidden, seed: 92);
            var w = RandomVector(hidden, seed: 93);
            var output = new Tensor<float>(rows, hidden);
            const float eps = 1e-5f;

            using var device = new ComputeDevice(ComputeBackend.CpuParallel);
            device.FusedResidualRmsNorm(x, res, output, w, eps);

            for (int r = 0; r < rows; r++)
            {
                double sumSq = 0;
                for (int i = 0; i < hidden; i++)
                {
                    double s = (double)x[r, i] + res[r, i];
                    sumSq += s * s;
                }

                double inv = 1.0 / Math.Sqrt(sumSq / hidden + eps);
                for (int i = 0; i < hidden; i++)
                {
                    double expected = ((double)x[r, i] + res[r, i]) * inv * w[i];
                    Assert.True(Math.Abs(expected - output[r, i]) <= Tolerance * 10, $"[{r},{i}] expected {expected}, actual {output[r, i]}");
                }
            }
        }

        [Theory]
        [InlineData(1, 1)]
        [InlineData(3, 13)]
        [InlineData(2, 5)]
        public void CpuDevice_FusedResidualLayerNorm_MatchesScalarReference(int rows, int hidden)
        {
            var x = RandomMatrix(rows, hidden, seed: 101);
            var res = RandomMatrix(rows, hidden, seed: 102);
            var w = RandomVector(hidden, seed: 103);
            var bias = RandomVector(hidden, seed: 104);
            var output = new Tensor<float>(rows, hidden);
            const float eps = 1e-5f;

            using var device = new ComputeDevice(ComputeBackend.CpuParallel);
            device.FusedResidualLayerNorm(x, res, output, w, bias, eps);

            AssertLayerNorm(x, res, w, bias, eps, output);
        }

        [Fact]
        public void FusedResidualNorms_EquivalentToUnfusedAddThenNorm()
        {
            const int rows = 3, hidden = 13;
            var x = RandomMatrix(rows, hidden, seed: 111);
            var res = RandomMatrix(rows, hidden, seed: 112);
            var w = RandomVector(hidden, seed: 113);

            var sum = new Tensor<float>(rows, hidden);
            BlasEngine.Add(x, res, sum);

            var unfused = new Tensor<float>(rows, hidden);
            var fused = new Tensor<float>(rows, hidden);
            BlasEngine.RmsNorm(sum, unfused, w);
            BlasEngine.FusedResidualRmsNorm(x, res, fused, w);
            AssertClose(unfused, fused, Tolerance * 10);

            BlasEngine.LayerNorm(sum, unfused, w);
            BlasEngine.FusedResidualLayerNorm(x, res, fused, w);
            AssertClose(unfused, fused, Tolerance * 10);
        }

        [Fact]
        public void Norms_LengthMismatch_Throw()
        {
            var x = new Tensor<float>(3, 13);
            var badOut = new Tensor<float>(3, 12);
            Assert.Throws<ArgumentException>(() => BlasEngine.RmsNorm(x, badOut));
            Assert.Throws<ArgumentException>(() => BlasEngine.LayerNorm(x, badOut));
            Assert.Throws<ArgumentException>(() => BlasEngine.FusedResidualRmsNorm(x, x, badOut));
            Assert.Throws<ArgumentException>(() => BlasEngine.FusedResidualLayerNorm(x, x, badOut));
        }

        #endregion

        #region Determinism

        [Fact]
        public void CpuKernels_AreDeterministicAcrossRepeatedRuns()
        {
            const int m = 7, k = 13, n = 5;
            var a = RandomMatrix(m, k, seed: 121);
            var b = RandomMatrix(k, n, seed: 122);

            using var device = new ComputeDevice(ComputeBackend.CpuParallel);
            var first = device.Gemm(a, b).ToArray();
            for (int run = 0; run < 5; run++)
            {
                Assert.Equal(first, device.Gemm(a, b).ToArray());
            }
        }

        #endregion

        #region Disposal Idempotency

        [Fact]
        public void ComputeDevice_CpuBackend_DoubleDispose_IsIdempotent()
        {
            var device = new ComputeDevice(ComputeBackend.CpuParallel);
            device.Dispose();
            device.Dispose();

            IComputeContext context = ComputeDevice.Create(ComputeBackend.CpuParallel);
            context.Dispose();
            context.Dispose();
        }

        [Fact]
        public void ComputeWorkerPool_DoubleDispose_IsIdempotent()
        {
            var pool = new ComputeWorkerPool(3);
            Assert.Equal(3, pool.WorkerCount);

            int sum = 0;
            pool.DispatchRange(10_000, 3, (start, end) =>
            {
                int local = 0;
                for (int i = start; i < end; i++) local++;
                Interlocked.Add(ref sum, local);
            });
            Assert.Equal(10_000, sum);

            pool.Dispose();
            pool.Dispose();
        }

        [Fact]
        public void NumaBuffer_DoubleDispose_IsIdempotent_AndBlocksAccess()
        {
            var buffer = NumaTopology.AllocateBuffer(4096);
            Assert.False(buffer.IsDisposed);
            Assert.Equal(4096, buffer.ByteSize);

            var span = buffer.AsSpan<int>();
            Assert.Equal(1024, span.Length);
            span[1023] = 42;
            Assert.Equal(42, buffer.AsSpan<int>()[1023]);

            buffer.Dispose();
            buffer.Dispose();

            Assert.True(buffer.IsDisposed);
            Assert.Equal(IntPtr.Zero, buffer.Pointer);
            Assert.Throws<ObjectDisposedException>(() => buffer.AsSpan());
        }

        #endregion

        #region Helpers

        private static float ScaledTolerance(int k) => Tolerance * Math.Max(1, k);

        private static Tensor<float> RandomMatrix(int rows, int cols, int seed) => RandomTensor(new[] { rows, cols }, seed);

        private static Tensor<float> RandomVector(int length, int seed) => RandomTensor(new[] { length }, seed);

        private static Tensor<float> RandomTensor(int[] shape, int seed)
        {
            var t = Tensor.Zeros<float>(shape);
            var rng = new Random(seed);
            var span = t.AsSpan();
            for (int i = 0; i < span.Length; i++)
            {
                span[i] = (float)(rng.NextDouble() * 2.0 - 1.0);
            }

            return t;
        }

        private static Tensor<float> NaiveGemm(Tensor<float> a, Tensor<float> b)
        {
            int m = a.Shape[0], k = a.Shape[1], n = b.Shape[1];
            var c = new Tensor<float>(m, n);
            for (int i = 0; i < m; i++)
            for (int j = 0; j < n; j++)
            {
                double sum = 0;
                for (int p = 0; p < k; p++) sum += (double)a[i, p] * b[p, j];
                c[i, j] = (float)sum;
            }

            return c;
        }

        private static void AssertLayerNorm(
            Tensor<float> x, Tensor<float>? residual, Tensor<float> w, Tensor<float> bias, float eps, Tensor<float> actual)
        {
            int rows = x.Shape[0], hidden = x.Shape[1];
            for (int r = 0; r < rows; r++)
            {
                var row = new double[hidden];
                double mean = 0;
                for (int i = 0; i < hidden; i++)
                {
                    row[i] = x[r, i] + (residual != null ? (double)residual[r, i] : 0.0);
                    mean += row[i];
                }

                mean /= hidden;
                double variance = 0;
                for (int i = 0; i < hidden; i++) variance += (row[i] - mean) * (row[i] - mean);
                double invStd = 1.0 / Math.Sqrt(variance / hidden + eps);

                for (int i = 0; i < hidden; i++)
                {
                    double expected = (row[i] - mean) * invStd * w[i] + bias[i];
                    Assert.True(Math.Abs(expected - actual[r, i]) <= Tolerance * 10, $"[{r},{i}] expected {expected}, actual {actual[r, i]}");
                }
            }
        }

        private static void AssertClose(Tensor<float> expected, Tensor<float> actual, float tolerance)
        {
            Assert.Equal(expected.Shape, actual.Shape);
            var e = expected.ToArray();
            var a = actual.ToArray();
            for (int i = 0; i < e.Length; i++)
            {
                Assert.True(Math.Abs(e[i] - a[i]) <= tolerance, $"index {i}: expected {e[i]}, actual {a[i]}");
            }
        }

        #endregion
    }
}
