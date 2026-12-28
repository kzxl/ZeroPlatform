using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Xunit;
using ZeroAsset.Cache;
using ZeroAsset.Sorting;
using ZeroAsset.Variants;

namespace ZeroAsset.Tests
{
    public class AssetCacheKeyAndVariantEdgeTests
    {
        [Theory]
        [InlineData("Photo.jpg")]
        [InlineData("C:/Photos/área/東京😀.jpg")]
        [InlineData("short")]
        public void Cache_key_matches_sha1_of_lowercase_utf8(string path)
        {
            Assert.Equal(ExpectedHash(path), AssetCacheKey.ComputeKey(path));
            Assert.Equal(AssetCacheKey.ComputeKey(path), AssetCacheKey.ComputeKey(path));
            Assert.Equal(AssetCacheKey.ComputeKey(path.ToUpperInvariant()), AssetCacheKey.ComputeKey(path));
        }

        [Fact]
        public void Cache_key_is_consistent_across_stack_and_long_path_boundaries()
        {
            foreach (string path in new[] { new string('a', 512), new string('é', 260), new string('x', 513), new string('界', 300) })
                Assert.Equal(ExpectedHash(path), AssetCacheKey.ComputeKey(path));
        }

        [Fact]
        public void Compound_key_includes_ticks_and_length_and_empty_paths_are_supported()
        {
            Assert.Equal(string.Empty, AssetCacheKey.ComputeKey(null));
            Assert.Equal(string.Empty, AssetCacheKey.ComputeKey("  "));
            Assert.Equal("_1_2", AssetCacheKey.ComputeCompoundKey(null, 1, 2));
            Assert.NotEqual(AssetCacheKey.ComputeCompoundKey("a", 1, 2), AssetCacheKey.ComputeCompoundKey("a", 2, 2));
            Assert.NotEqual(AssetCacheKey.ComputeCompoundKey("a", 1, 2), AssetCacheKey.ComputeCompoundKey("a", 1, 3));
        }

        [Fact]
        public void Variant_parser_handles_nested_zero_case_and_filename_edges()
        {
            Assert.True(VariantIdentifier.IsVariant("Photo#vc1#vc2.jpg"));
            Assert.Equal(2, VariantIdentifier.GetVariantIndex("Photo#vc1#vc2.jpg"));
            Assert.False(VariantIdentifier.IsVariant("Photo#vc0.jpg"));
            Assert.Equal(0, VariantIdentifier.GetVariantIndex("Photo#vc0.jpg"));
            Assert.True(VariantIdentifier.IsVariant("Photo#VC3.JPG"));
            Assert.True(VariantIdentifier.IsVariant("archive.final.raw#vc3.jpg"));
            Assert.False(VariantIdentifier.IsVariant("archive.final#vc3.raw.jpg"));
            Assert.True(VariantIdentifier.IsVariant("Photo#vc3"));
            Assert.False(VariantIdentifier.IsVariant("Photo#vc-3.jpg"));
            Assert.Equal("Photo.jpg", VariantIdentifier.BuildVariantPath("Photo.jpg", -3));
        }

        [Fact]
        public void Hierarchical_comparer_is_antisymmetric_and_transitive()
        {
            var items = new List<Item>
            {
                new Item("B#vc1.jpg", 9), new Item("A#vc2.jpg", 1), new Item("C.jpg", 3),
                new Item("A.jpg", 2), new Item("B.jpg", 4), new Item("A#vc1.jpg", 8), new Item("C#vc1.jpg", 0)
            };
            var comparer = new HierarchicalContiguousComparer<Item>(items, x => x.Path, (a, b) => a.Rank.CompareTo(b.Rank));
            for (int i = 0; i < items.Count; i++)
                for (int j = 0; j < items.Count; j++)
                {
                    int ij = Math.Sign(comparer.Compare(items[i], items[j]));
                    Assert.Equal(-ij, Math.Sign(comparer.Compare(items[j], items[i])));
                    for (int k = 0; k < items.Count; k++)
                        if (ij < 0 && comparer.Compare(items[j], items[k]) < 0)
                            Assert.True(comparer.Compare(items[i], items[k]) < 0);
                }
        }

        private sealed class Item
        {
            public Item(string path, int rank) { Path = path; Rank = rank; }
            public string Path { get; }
            public int Rank { get; }
        }

        private static string ExpectedHash(string path)
        {
            using (SHA1 sha = SHA1.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(path.ToLowerInvariant())))
                    .Replace("-", string.Empty).ToLowerInvariant();
        }
    }

    internal static class ByteArrayTestExtensions
    {
    }
}
