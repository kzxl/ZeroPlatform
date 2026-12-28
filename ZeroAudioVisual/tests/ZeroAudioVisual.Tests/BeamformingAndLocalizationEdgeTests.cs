using Xunit;
using ZeroAudioVisual.Acoustic;

namespace ZeroAudioVisual.Tests
{
    public class BeamformingAndLocalizationEdgeTests
    {
        [Fact]
        public void AcousticBuffer_ReportsFiniteZeroMetricsForSilentInput()
        {
#pragma warning disable CS0618
            var buffer = new AcousticWaveBuffer(16, sampleRate: 48000);
#pragma warning restore CS0618
            buffer.Write(new float[16]);
            var metrics = buffer.ComputeMetrics();

            Assert.Equal(0, metrics.Peak);
            Assert.Equal(0, metrics.Rms);
            Assert.True(float.IsFinite(metrics.CrestFactor));
#pragma warning disable CS0618
            Assert.Equal(0, metrics.CrestFactor);
#pragma warning restore CS0618
        }
    }
}
