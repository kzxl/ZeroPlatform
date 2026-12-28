using System;
using System.Security.Cryptography;
using System.Text;
using Xunit;
using ZeroSecurity.Common;
using ZeroSecurity.Crypto;
using ZeroSecurity.Hashing;
using ZeroSecurity.Matching;
using ZeroSecurity.Tokens;

namespace ZeroSecurity.Tests;

public sealed class CryptoRfcVectorTests
{
    private static byte[] Hex(string value) => Convert.FromHexString(value);
    private static string Hex(ReadOnlySpan<byte> value) => Convert.ToHexString(value).ToLowerInvariant();

    [Theory]
    [InlineData("", "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855")]
    [InlineData("abc", "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad")]
    [InlineData("abcdbcdecdefdefgefghfghighijhijkijkljklmklmnlmnomnopnopq", "248d6a61d20638b8e5c026930c3e6039a33ce45964ff2167f6ecedd419db06c1")]
    public void Sha256_Fips180_4Vectors(string input, string expected) => Assert.Equal(expected, FastSha256.HashHex(Encoding.ASCII.GetBytes(input)));

    [Fact]
    public void HmacSha256_Rfc4231Cases1To4()
    {
        Assert.Equal("b0344c61d8db38535ca8afceaf0bf12b881dc200c9833da726e9376c2e32cff7", HmacSha256.HashHex(Repeat(0x0b, 20), Encoding.ASCII.GetBytes("Hi There")));
        Assert.Equal("5bdcc146bf60754e6a042426089575c75a003f089d2739839dec58b964ec3843", HmacSha256.HashHex(Encoding.ASCII.GetBytes("Jefe"), Encoding.ASCII.GetBytes("what do ya want for nothing?")));
        Assert.Equal("773ea91e36800e46854db8ebd09181a72959098b3ef8c122d9635514ced565fe", HmacSha256.HashHex(Repeat(0xaa, 20), Repeat(0xdd, 50)));
        Assert.Equal("82558a389a443c0ea4cc819899f2083a85f0faa3e578f8077a2e3ff46729665b", HmacSha256.HashHex(Hex("0102030405060708090a0b0c0d0e0f10111213141516171819"), Repeat(0xcd, 50)));
        Assert.Equal("60e431591ee0b67f0d8a26aacbf5b77f8e0bc6213728c5140546040f0ee37f54", HmacSha256.HashHex(Repeat(0xaa, 131), Encoding.ASCII.GetBytes("Test Using Larger Than Block-Size Key - Hash Key First")));
    }

    [Fact]
    public void Hkdf_Rfc5869Cases1And3()
    {
        byte[] ikm = Repeat(0x0b, 22);
        byte[] salt = Hex("000102030405060708090a0b0c");
        byte[] info = Hex("f0f1f2f3f4f5f6f7f8f9");
        Span<byte> output = stackalloc byte[42];
        Hkdf.DeriveKey(salt, ikm, info, output);
        Assert.Equal("3cb25f25faacd57a90434f64d0362f2a2d2d0a90cf1a5a4c5db02d56ecc4c5bf34007208d5b887185865", Hex(output));

        byte[] ikm3 = Repeat(0x0b, 22);
        Span<byte> prk = stackalloc byte[32];
        Span<byte> okm = stackalloc byte[42];
        Hkdf.Extract(ReadOnlySpan<byte>.Empty, ikm3, prk);
        Hkdf.Expand(prk, ReadOnlySpan<byte>.Empty, okm);
        Assert.Equal("8da4e775a563c18f715f802a063c5a31b8a11f5c5ee1879ec3454e5f3c738d2d9d201395faa4b61a96c8", Hex(okm));
    }

    [Fact]
    public void Pbkdf2_HmacSha256_StandardVectors()
    {
        var salt = Encoding.ASCII.GetBytes("salt");
        foreach ((int iterations, string expected) in new[] {
            (1, "120fb6cffcf8b32c43e7225256c4f837a86548c92ccc35480805987cb70be17b"),
            (2, "ae4d0c95af6b46d32d0adff928f06dd02a303f8ef3c251dfd6e2d85a95474c43"),
            (4096, "c5e478d59288c841aa530db6845c4c8d962893a001ce4e11a4963873aa98134a") })
        {
            Span<byte> actual = stackalloc byte[32];
            Pbkdf2.DeriveKey("password", salt, iterations, actual);
            Assert.Equal(expected, Hex(actual));
        }
    }

    [Theory]
    [InlineData("", "af1349b9f5f9a1a6a0404dea36dcc9499bcb25c9adc112b7cc9a93cae41f3262")]
    [InlineData("abc", "6437b3ac38465133ffb63b75273a8db548c558465d79db03fd359c6cd5bd9d85")]
    public void Blake3_OfficialShortVectors(string input, string expected) => Assert.Equal(expected, Blake3.HashHex(Encoding.ASCII.GetBytes(input)));

    [Fact]
    public void Blake3_MultiChunk_IsDeterministic()
    {
        var input = new byte[4097];
        for (int i = 0; i < input.Length; i++) input[i] = (byte)i;
        Assert.Equal(Blake3.HashHex(input), Blake3.HashHex(input));
    }

    [Fact]
    public void ChaCha20Poly1305_Rfc8439AeadVector_AndRejectsTampering()
    {
        byte[] key = Hex("808182838485868788898a8b8c8d8e8f909192939495969798999a9b9c9d9e9f");
        byte[] nonce = Hex("070000004041424344454647");
        byte[] aad = Hex("50515253c0c1c2c3c4c5c6c7");
        byte[] plaintext = Encoding.ASCII.GetBytes("Ladies and Gentlemen of the class of '99: If I could offer you only one tip for the future, sunscreen would be it.");
        byte[] expectedCipher = Hex("d31a8d34648e60db7b86afbc53ef7ec2a4aded51296e08fea9e2b5a736ee62d63dbea45e8ca9671282fafb69da92728b1a71de0a9e060b2905d6a5b67ecd3b3692ddbd7f2d778b8c9803aee328091b58fab324e4fad675945585808b4831d7bc3ff4def08e4b7a9de576d26586cec64b6116");
        byte[] expectedTag = Hex("1ae10b594f09e26a7e902ecbd0600691");
        byte[] cipher = new byte[plaintext.Length];
        byte[] tag = new byte[16];
        byte[] output = new byte[plaintext.Length];

        ZeroSecurity.Crypto.ChaCha20Poly1305.Encrypt(key, nonce, aad, plaintext, cipher, tag);
        Assert.Equal(expectedCipher, cipher);
        Assert.Equal(expectedTag, tag);
        Assert.True(ZeroSecurity.Crypto.ChaCha20Poly1305.Decrypt(key, nonce, aad, cipher, tag, output));
        Assert.Equal(plaintext, output);

        byte[] badTag = (byte[])tag.Clone(); badTag[15] ^= 1;
        Assert.False(ZeroSecurity.Crypto.ChaCha20Poly1305.Decrypt(key, nonce, aad, cipher, badTag, output));
        byte[] badCipher = (byte[])cipher.Clone(); badCipher[0] ^= 1;
        Assert.False(ZeroSecurity.Crypto.ChaCha20Poly1305.Decrypt(key, nonce, aad, badCipher, tag, output));
        byte[] badAad = (byte[])aad.Clone(); badAad[0] ^= 1;
        Assert.False(ZeroSecurity.Crypto.ChaCha20Poly1305.Decrypt(key, nonce, badAad, cipher, tag, output));
    }

    [Fact]
    public void XChaCha20Poly1305_RoundTrip_AndRejectsTampering()
    {
        byte[] key = new byte[32];
        byte[] nonce = new byte[24];
        byte[] aad = Encoding.ASCII.GetBytes("zero-security-xchacha");
        byte[] plaintext = Encoding.ASCII.GetBytes("XChaCha20-Poly1305 extended nonce verification payload.");
        for (int i = 0; i < key.Length; i++) key[i] = (byte)i;
        for (int i = 0; i < nonce.Length; i++) nonce[i] = (byte)(i + 3);
        byte[] cipher = new byte[plaintext.Length], tag = new byte[16], output = new byte[plaintext.Length];
        XChaCha20Poly1305.Encrypt(key, nonce, aad, plaintext, cipher, tag);
        Assert.True(XChaCha20Poly1305.Decrypt(key, nonce, aad, cipher, tag, output));
        Assert.Equal(plaintext, output);
        tag[15] ^= 1;
        Assert.False(XChaCha20Poly1305.Decrypt(key, nonce, aad, cipher, tag, output));
    }

    [Fact]
    public void X25519_Rfc7748VectorsAndRejectsAllZeroLowOrderPeer()
    {
        byte[] alice = Hex("77076d0a7318a57d3c16c17251b26645df4c2f87ebc0992ab177fba51db92c2a");
        byte[] bob = Hex("5dab087e624a8a4b79e17f8b83800ee66f3bb1292618b6fd1c2f8b27ff88e0eb");
        Span<byte> ap = stackalloc byte[32]; Span<byte> bp = stackalloc byte[32];
        X25519.GetPublicKey(alice, ap); X25519.GetPublicKey(bob, bp);
        Assert.Equal("8520f0098930a754748b7ddcb43ef75a0dbf3a0d26381af4eba4a98eaa9b4e6a", Hex(ap));
        Assert.Equal("de9edb7d7b7dc1b4d35b61c2ece435373f8343c85b78674dadfc7e146f882b4f", Hex(bp));
        Span<byte> sa = stackalloc byte[32]; Span<byte> sb = stackalloc byte[32];
        X25519.Agree(alice, bp, sa); X25519.Agree(bob, ap, sb);
        Assert.Equal("4a5d9d5ba4ce2de1728e3bf480350f25e07e21c947d19e3376f09b3c1e161742", Hex(sa)); Assert.Equal(Hex(sa), Hex(sb));
        Assert.Throws<CryptographicException>(() => X25519.Agree(alice, new byte[32], new byte[32]));
    }

    [Fact]
    public void Totp_AcceptsOneStepSkewAndRejectsOutsideWindow()
    {
        byte[] key = Encoding.ASCII.GetBytes("12345678901234567890"); const long now = 59;
        Assert.True(Totp.VerifyTotp(key, Totp.GenerateTotp(key, 30), window: 1, unixTimeSeconds: now));
        Assert.True(Totp.VerifyTotp(key, Totp.GenerateTotp(key, 60), window: 1, unixTimeSeconds: now));
        Assert.False(Totp.VerifyTotp(key, Totp.GenerateTotp(key, 120), window: 1, unixTimeSeconds: now));
    }

    [Fact]
    public void MemoryAndMatchingBoundariesAreHandled()
    {
        Assert.True(CryptoMemory.ConstantTimeEquals(new byte[] { 1, 2 }, new byte[] { 1, 2 }));
        Assert.False(CryptoMemory.ConstantTimeEquals(new byte[] { 0, 2 }, new byte[] { 1, 2 }));
        Assert.False(CryptoMemory.ConstantTimeEquals(new byte[] { 1, 0 }, new byte[] { 1, 2 }));
        Assert.False(CryptoMemory.ConstantTimeEquals(new byte[] { 1 }, new byte[] { 1, 2 }));
        var scope = new SecureMemoryScope(16); scope.Span.Fill(0xa5); scope.Dispose(); Assert.True(scope.IsDisposed);

        var bloom = new BloomFilter(10, 0.01); bloom.Add(ReadOnlySpan<byte>.Empty); Assert.True(bloom.Contains(ReadOnlySpan<byte>.Empty));
        var cuckoo = new CuckooFilter(10); Assert.False(cuckoo.Contains(ReadOnlySpan<byte>.Empty)); Assert.True(cuckoo.Add(ReadOnlySpan<byte>.Empty)); Assert.True(cuckoo.Contains(ReadOnlySpan<byte>.Empty));
        Assert.Empty(new AhoCorasick(Array.Empty<string>()).Search(string.Empty));
        Assert.Empty(new AhoCorasick(new[] { "" }).Search("boundary"));
        var trie = new RadixIpTrie(); Assert.False(trie.TryMatch("not-an-ip", out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => trie.AddCidr("10.0.0.0/33", "bad"));
    }

    private static byte[] Repeat(byte value, int count)
    {
        var result = new byte[count]; Array.Fill(result, value); return result;
    }
}


