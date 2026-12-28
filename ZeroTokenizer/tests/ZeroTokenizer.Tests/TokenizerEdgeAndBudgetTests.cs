using System;
using System.Linq;
using Xunit;
using ZeroTokenizer.Core.Abstractions;
using ZeroTokenizer.Core.Budget;
using ZeroTokenizer.Core.Tiktoken;
using ZeroTokenizer.Core.Vietnamese;

namespace ZeroTokenizer.Tests
{
    public class TokenizerEdgeAndBudgetTests
    {
        private static ITokenizer CreateTokenizer(string kind) => kind switch
        {
            "cl100k" => TiktokenTokenizer.CreateCl100kBase(),
            "vi-erp" => VietnameseErpTokenizer.CreateDefault(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        // ---------------------------------------------------------------
        // Empty / whitespace round-trips
        // ---------------------------------------------------------------

        [Theory]
        [InlineData("cl100k")]
        [InlineData("vi-erp")]
        public void Encode_EmptyInput_ReturnsNoTokens_AndDecodeEmptyReturnsEmpty(string kind)
        {
            var tokenizer = CreateTokenizer(kind);

            Assert.Empty(tokenizer.Encode(string.Empty));
            Assert.Empty(tokenizer.Encode(null!));
            Assert.Equal(0, tokenizer.Encode(ReadOnlySpan<char>.Empty, Span<int>.Empty));
            Assert.Equal(string.Empty, tokenizer.Decode(ReadOnlySpan<int>.Empty));
            Assert.Equal(0, tokenizer.Decode(ReadOnlySpan<int>.Empty, Span<char>.Empty));
            Assert.Equal(0, tokenizer.CountTokens(ReadOnlySpan<char>.Empty));
        }

        [Theory]
        [InlineData("cl100k", " ")]
        [InlineData("cl100k", "    ")]
        [InlineData("cl100k", "\t\n  \r\n\t")]
        [InlineData("cl100k", "\u00A0\u2003\u3000")]
        [InlineData("vi-erp", " ")]
        [InlineData("vi-erp", "\t\n  \r\n\t")]
        [InlineData("vi-erp", "\u00A0\u2003\u3000")]
        public void WhitespaceOnlyInput_RoundTripsLosslessly(string kind, string text)
        {
            var tokenizer = CreateTokenizer(kind);

            int[] tokens = tokenizer.Encode(text);

            Assert.NotEmpty(tokens);
            Assert.Equal(text, tokenizer.Decode(tokens));
        }

        // ---------------------------------------------------------------
        // UTF-8 multibyte round-trips
        // ---------------------------------------------------------------

        [Theory]
        [InlineData("cl100k", "Tiếng Việt có dấu: ắ ặ ỗ ữ ự đ Đ — Nguyễn Thị Ánh Tuyết")]
        [InlineData("cl100k", "日本語の文章と中文字符，한국어 문장")]
        [InlineData("cl100k", "😀 👨‍👩‍👧‍👦 🏳️‍🌈 🇻🇳 ✅")]
        [InlineData("cl100k", "Mixed: kho 🏭 倉庫 nhà máy 工場 ok")]
        [InlineData("vi-erp", "Tiếng Việt có dấu: ắ ặ ỗ ữ ự đ Đ — Nguyễn Thị Ánh Tuyết")]
        [InlineData("vi-erp", "日本語の文章と中文字符，한국어 문장")]
        [InlineData("vi-erp", "😀 👨‍👩‍👧‍👦 🏳️‍🌈 🇻🇳 ✅")]
        [InlineData("vi-erp", "Mixed: kho 🏭 倉庫 nhà máy 工場 ok")]
        public void MultibyteUtf8Input_RoundTripsLosslessly(string kind, string text)
        {
            var tokenizer = CreateTokenizer(kind);

            int[] tokens = tokenizer.Encode(text);

            Assert.NotEmpty(tokens);
            Assert.Equal(text, tokenizer.Decode(tokens));
        }

        [Fact]
        public void SpanEncodeDecode_ExactSizedBuffers_RoundTrip_AndUndersizedBuffersThrow()
        {
            var tokenizer = TiktokenTokenizer.CreateCl100kBase();
            const string text = "Kho 倉庫 🏭";

            int[] expected = tokenizer.Encode(text);
            var ids = new int[expected.Length];
            Assert.Equal(expected.Length, tokenizer.Encode(text.AsSpan(), ids));
            Assert.Equal(expected, ids);

            var chars = new char[text.Length];
            Assert.Equal(text.Length, tokenizer.Decode(ids, chars));
            Assert.Equal(text, new string(chars));

            Assert.Throws<ArgumentException>(() => tokenizer.Encode(text.AsSpan(), new int[expected.Length - 1]));
            Assert.Throws<ArgumentException>(() => tokenizer.Decode(ids, new char[text.Length - 1]));
        }

        // ---------------------------------------------------------------
        // Unknown / out-of-range token IDs
        // ---------------------------------------------------------------

        [Theory]
        [InlineData("cl100k")]
        [InlineData("vi-erp")]
        public void Decode_OnlyUnknownTokenIds_ReturnsEmptyWithoutThrowing(string kind)
        {
            var tokenizer = CreateTokenizer(kind);
            int[] unknown = { -1, int.MinValue, int.MaxValue, tokenizer.VocabularySize + 1000 };

            Assert.Equal(string.Empty, tokenizer.Decode(unknown));
        }

        [Fact]
        public void Decode_UnknownTokenIdsInterleaved_AreSkipped_AndMultibyteSequenceSurvives()
        {
            var tokenizer = TiktokenTokenizer.CreateCl100kBase();
            const string text = "Đ🏭";

            int[] tokens = tokenizer.Encode(text);
            Assert.True(tokens.Length > 1, "Expected byte-level fallback to produce multiple tokens.");

            // Inject unknown IDs between every token (including inside a UTF-8 byte sequence).
            int[] polluted = tokens
                .SelectMany(t => new[] { -7, t, int.MaxValue })
                .ToArray();

            Assert.Equal(text, tokenizer.Decode(polluted));
        }

        [Fact]
        public void Decode_TruncatedUtf8ByteSequence_ProducesReplacementCharInsteadOfThrowing()
        {
            var tokenizer = TiktokenTokenizer.CreateCl100kBase();

            int[] tokens = tokenizer.Encode("🏭"); // 4 UTF-8 bytes -> byte-level fallback tokens
            Assert.True(tokens.Length >= 2);

            string decoded = tokenizer.Decode(tokens.AsSpan(0, 1));

            Assert.Contains('\uFFFD', decoded);
        }

        // ---------------------------------------------------------------
        // TokenBudgeter boundary cases
        // ---------------------------------------------------------------

        /// <summary>
        /// Builds content whose heuristic cl100k token count is exactly 2 * wordCount - 1
        /// (each 4-letter word = 1 token, each single space = 1 token).
        /// </summary>
        private static string MakeContent(string marker, int wordCount)
        {
            Assert.Equal(4, marker.Length);
            return string.Join(" ", new[] { marker }.Concat(Enumerable.Repeat("abcd", wordCount - 1)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-50)]
        [InlineData(1)]
        public void TokenBudgeter_ZeroOrTinyBudget_IsClampedToMinimum128(int requested)
        {
            var budgeter = new TokenBudgeter(TiktokenTokenizer.CreateCl100kBase(), requested);

            Assert.Equal(128, budgeter.MaxContextTokens);
            Assert.Equal(string.Empty, budgeter.BuildPackedPrompt());
        }

        [Fact]
        public void TokenBudgeter_NullTokenizer_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new TokenBudgeter(null!, 512));
        }

        [Fact]
        public void TokenBudgeter_SingleOversizedItem_IsDropped()
        {
            var tokenizer = TiktokenTokenizer.CreateCl100kBase();
            var budgeter = new TokenBudgeter(tokenizer, maxContextTokens: 128);

            string huge = MakeContent("HUGE", 200); // 399 tokens
            Assert.True(tokenizer.CountTokens(huge.AsSpan()) > 128);

            budgeter.AddSystemPrompt(huge);

            Assert.Equal(1, budgeter.CandidateCount);
            Assert.Equal(string.Empty, budgeter.BuildPackedPrompt());
        }

        [Fact]
        public void TokenBudgeter_OversizedHighPriorityItem_DoesNotBlockSmallerLowerPriorityItems()
        {
            var budgeter = new TokenBudgeter(TiktokenTokenizer.CreateCl100kBase(), maxContextTokens: 128);

            budgeter.AddSystemPrompt(MakeContent("HUGE", 200));
            budgeter.AddKnowledgeItem(MakeContent("TINY", 3), priority: 1);

            string packed = budgeter.BuildPackedPrompt();

            Assert.DoesNotContain("HUGE", packed);
            Assert.Equal(MakeContent("TINY", 3), packed);
        }

        [Fact]
        public void TokenBudgeter_ItemExactlyFillingBudget_IsAccepted_AndOneTokenMoreIsRejected()
        {
            var tokenizer = TiktokenTokenizer.CreateCl100kBase();
            Assert.Equal(1, tokenizer.CountTokens("\n\n".AsSpan())); // separator cost

            // 64 words -> 127 tokens + 1 separator token = 128 == budget.
            string exact = MakeContent("EXCT", 64);
            Assert.Equal(127, tokenizer.CountTokens(exact.AsSpan()));

            var fits = new TokenBudgeter(tokenizer, maxContextTokens: 128);
            fits.AddUserMessage(exact);
            Assert.Equal(exact, fits.BuildPackedPrompt());

            // Append one more token ("!" punctuation) -> 129 cost > 128.
            var overflows = new TokenBudgeter(tokenizer, maxContextTokens: 128);
            overflows.AddUserMessage(exact + "!");
            Assert.Equal(string.Empty, overflows.BuildPackedPrompt());
        }

        [Fact]
        public void TokenBudgeter_PriorityDecidesSelection_ButOutputKeepsInsertionOrder()
        {
            var budgeter = new TokenBudgeter(TiktokenTokenizer.CreateCl100kBase(), maxContextTokens: 128);

            // Each item costs 59 + 1 separator = 60 tokens; only two fit into 128.
            budgeter.AddKnowledgeItem(MakeContent("LOWP", 30), priority: 10);
            budgeter.AddKnowledgeItem(MakeContent("HIGH", 30), priority: 900);
            budgeter.AddKnowledgeItem(MakeContent("MIDP", 30), priority: 500);

            string packed = budgeter.BuildPackedPrompt();

            Assert.DoesNotContain("LOWP", packed);
            Assert.Contains("HIGH", packed);
            Assert.Contains("MIDP", packed);
            Assert.True(packed.IndexOf("HIGH", StringComparison.Ordinal) < packed.IndexOf("MIDP", StringComparison.Ordinal),
                "Accepted items must be emitted in original insertion order, not priority order.");
        }

        [Fact]
        public void TokenBudgeter_Clear_RemovesAllCandidates()
        {
            var budgeter = new TokenBudgeter(TiktokenTokenizer.CreateCl100kBase(), maxContextTokens: 256);
            budgeter.AddSystemPrompt("System prompt");
            budgeter.AddToolResult("erp.query", "rows=3");
            Assert.Equal(2, budgeter.CandidateCount);

            budgeter.Clear();

            Assert.Equal(0, budgeter.CandidateCount);
            Assert.Equal(string.Empty, budgeter.BuildPackedPrompt());
        }
    }
}
