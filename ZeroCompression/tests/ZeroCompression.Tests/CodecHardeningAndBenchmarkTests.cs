using System;
using System.IO;
using System.Text;
using Xunit;
using ZeroCompression.Core;
using ZeroCompression.Core.Benchmarks;
using ZeroCompression.Core.Crypto;

namespace ZeroCompression.Tests;

public sealed class CodecHardeningAndBenchmarkTests
{
    private static readonly CompressionMethod[] RegisteredMethods =
    {
        CompressionMethod.Zstd,
        CompressionMethod.Lzma,
        CompressionMethod.Brotli,
        CompressionMethod.Deflate,
        CompressionMethod.GZip,
        CompressionMethod.Store,
        CompressionMethod.ZeroTelemetry
    };

    [Theory]
    [InlineData(CompressionMethod.Zstd)]
    [InlineData(CompressionMethod.Lzma)]
    [InlineData(CompressionMethod.Brotli)]
    [InlineData(CompressionMethod.Deflate)]
    [InlineData(CompressionMethod.GZip)]
    [InlineData(CompressionMethod.Store)]
    [InlineData(CompressionMethod.ZeroTelemetry)]
    public void Codec_EmptyAndSingleByte_RoundTripsCleanly(CompressionMethod method)
    {
        foreach (byte[] payload in new[] { Array.Empty<byte>(), new byte[] { 0x5A } })
        {
            using var compressed = new MemoryStream();
            using (var writer = CodecRegistry.WrapCompress(compressed, new CompressionOptions { Method = method, Level = 1, Workers = 1 }))
            {
                if (payload.Length > 0)
                    writer.Write(payload, 0, payload.Length);
            }

            compressed.Position = 0;
            using var restored = new MemoryStream();
            using (var reader = CodecRegistry.WrapDecompress(compressed, method))
            {
                reader.CopyTo(restored);
            }

            Assert.Equal(payload, restored.ToArray());
        }
    }

    [Theory]
    [InlineData(CompressionMethod.Zstd)]
    [InlineData(CompressionMethod.Brotli)]
    [InlineData(CompressionMethod.Deflate)]
    [InlineData(CompressionMethod.GZip)]
    public void Codec_TruncatedPayload_RejectsOrThrows(CompressionMethod method)
    {
        byte[] input = Encoding.UTF8.GetBytes(new string('A', 4096) + "tail-verification");
        using var compressed = new MemoryStream();
        using (var writer = CodecRegistry.WrapCompress(compressed, new CompressionOptions { Method = method, Level = 1, Workers = 1 }))
        {
            writer.Write(input, 0, input.Length);
        }

        byte[] full = compressed.ToArray();
        Assert.True(full.Length > 4);
        byte[] truncated = new byte[Math.Max(1, full.Length / 2)];
        Buffer.BlockCopy(full, 0, truncated, 0, truncated.Length);

        bool failedOrIncomplete = false;
        try
        {
            using var src = new MemoryStream(truncated);
            using var reader = CodecRegistry.WrapDecompress(src, method);
            using var outMs = new MemoryStream();
            reader.CopyTo(outMs);
            failedOrIncomplete = outMs.Length != input.Length;
        }
        catch (Exception)
        {
            failedOrIncomplete = true;
        }

        Assert.True(failedOrIncomplete);
    }

    [Fact]
    public void PayloadCrypto_WrongKeyAndBitFlip_AreRejected()
    {
        byte[] plaintext = Encoding.UTF8.GetBytes("ZeroCompression AEAD integrity verification payload 1234567890.");
        using var encrypted = new MemoryStream();
        using (var enc = PayloadCrypto.CreateEncryptor(encrypted, "correct-horse-battery-staple"))
        {
            enc.Write(plaintext, 0, plaintext.Length);
        }

        byte[] blob = encrypted.ToArray();

        using (var checkMs = new MemoryStream(blob))
        {
            Assert.True(PayloadCrypto.CheckPassword(checkMs, "correct-horse-battery-staple"));
            Assert.False(PayloadCrypto.CheckPassword(checkMs, "wrong-password"));
        }

        using (var wrongMs = new MemoryStream(blob))
        {
            Assert.Throws<InvalidDataException>(() => PayloadCrypto.CreateDecryptor(wrongMs, "wrong-password"));
        }

        // Flip a bit in the ciphertext body (last byte of payload)
        byte[] tampered = (byte[])blob.Clone();
        tampered[^1] ^= 0x01;
        using (var tamperMs = new MemoryStream(tampered))
        using (var dec = PayloadCrypto.CreateDecryptor(tamperMs, "correct-horse-battery-staple"))
        using (var outMs = new MemoryStream())
        {
            Assert.Throws<InvalidDataException>(() => dec.CopyTo(outMs));
        }

        // Truncate before termination block
        byte[] truncated = new byte[blob.Length - 2];
        Buffer.BlockCopy(blob, 0, truncated, 0, truncated.Length);
        using (var truncMs = new MemoryStream(truncated))
        using (var dec = PayloadCrypto.CreateDecryptor(truncMs, "correct-horse-battery-staple"))
        using (var outMs = new MemoryStream())
        {
            Assert.ThrowsAny<IOException>(() => dec.CopyTo(outMs));
        }
    }

    [Fact]
    public void CompressionBenchmarkSuite_SmokeRun_AchievesPositiveRatio()
    {
        Assert.Equal(7, RegisteredMethods.Length);
        var telemetry = CompressionBenchmarkSuite.GenerateTelemetryDataset(sampleCount: 1000);
        var report = CompressionBenchmarkSuite.BenchmarkDataset(
            "Telemetry Smoke",
            "Compact telemetry verification dataset",
            telemetry.RawBytes,
            (telemetry.Timestamps, telemetry.Values));

        Assert.NotEmpty(report.Results);
        Assert.All(report.Results, r =>
        {
            Assert.True(r.RoundtripVerified, $"Roundtrip failed for {r.CodecName}");
            Assert.True(r.RatioPercent > 0, $"Expected positive compression ratio for {r.CodecName}, got {r.RatioPercent:F2}%");
        });
    }
}
