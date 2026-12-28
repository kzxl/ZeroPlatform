using System;
using Xunit;
using ZeroText.Localization;
using ZeroText.Matching;
using ZeroText.Normalization;
using ZeroText.Validation;

namespace ZeroText.Tests
{
    public class UnicodeBoundaryAndFuzzTests
    {
        [Fact]
        public void Normalizer_handles_unicode_boundaries_and_is_idempotent()
        {
            Assert.Equal(VietnameseSearchNormalizer.Normalize("e\u0302\u0301"), VietnameseSearchNormalizer.Normalize("\u1ebf"));
            Assert.Equal("dd", VietnameseSearchNormalizer.Normalize("đĐ"));
            string mixed = "Tiếng Việt Latin 中文 😀 𝄞";
            Assert.Equal(VietnameseSearchNormalizer.Normalize(mixed), VietnameseSearchNormalizer.Normalize(VietnameseSearchNormalizer.Normalize(mixed)));
            Assert.Equal(string.Empty, VietnameseSearchNormalizer.Normalize(null));
            Assert.Equal("   ", VietnameseSearchNormalizer.Normalize("   "));
            string large = new string('ế', 9000);
            Assert.Equal(VietnameseSearchNormalizer.Normalize(large), VietnameseSearchNormalizer.Normalize(VietnameseSearchNormalizer.Normalize(large)));
        }

        [Fact]
        public void Currency_words_cover_signs_scales_and_regional_options()
        {
            Assert.Equal("Không", VnCurrencyWords.ToVnWords(0));
            Assert.StartsWith("Âm ", VnCurrencyWords.ToVnWords(-42));
            foreach (long value in new long[] { 10, 100, 1000, 1000000, 1000000000, 1000000000000, 1000000000000000 })
                Assert.False(string.IsNullOrWhiteSpace(VnCurrencyWords.ToVnWords(value)));
            Assert.Contains("nghìn", VnCurrencyWords.ToVnWords(1000));
            Assert.Contains("ngàn", VnCurrencyWords.ToVnWords(1000, VnWordsOptions.SouthernDialect));
            Assert.Contains("linh", VnCurrencyWords.ToVnWords(105));
            Assert.Contains("lẻ", VnCurrencyWords.ToVnWords(105, VnWordsOptions.SouthernDialect));
        }

        [Fact]
        public void Fuzzy_matching_handles_empty_unicode_extremes_and_monotonic_scores()
        {
            Assert.Equal(1d, FastFuzzyMatch.JaroWinklerSimilarity(ReadOnlySpan<char>.Empty, ReadOnlySpan<char>.Empty));
            Assert.Equal(1d, FastFuzzyMatch.LevenshteinSimilarity("same".AsSpan(), "same".AsSpan()));
            Assert.InRange(FastFuzzyMatch.JaroSimilarity("đường😀".AsSpan(), "đường😃".AsSpan()), 0d, 1d);
            Assert.Equal(1000, FastFuzzyMatch.LevenshteinDistance(new string('a', 1000).AsSpan(), new string('b', 1000).AsSpan()));
            double near = FastFuzzyMatch.LevenshteinSimilarity("abc".AsSpan(), "abd".AsSpan());
            double far = FastFuzzyMatch.LevenshteinSimilarity("abc".AsSpan(), "xyz".AsSpan());
            Assert.True(near > far);
            Assert.Equal(near, FastFuzzyMatch.LevenshteinSimilarity("abc".AsSpan(), "abd".AsSpan()));
        }

        [Fact]
        public void Master_data_validators_reject_malformed_and_accept_boundaries()
        {
            Assert.True(VnMasterDataValidators.IsValidMst("0100109106"));
            Assert.False(VnMasterDataValidators.IsValidMst("0100109106000"));
            Assert.False(VnMasterDataValidators.IsValidMst("010010910X"));
            Assert.True(VnMasterDataValidators.IsValidPhone("+84 901 234 567"));
            Assert.False(VnMasterDataValidators.IsValidPhone("+84 001 234 567"));
            Assert.True(VnMasterDataValidators.IsValidCccd("001200123456"));
            Assert.False(VnMasterDataValidators.IsValidCccd("000200123456"));
            Assert.False(VnMasterDataValidators.IsValidCccd("00120012345X"));
            Assert.False(VnMasterDataValidators.IsValidCccd("1234567890"));
        }
    }
}
