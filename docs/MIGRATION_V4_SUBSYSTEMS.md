# Subsystem Migration Guide for Version 4

The compatibility symbols listed below remain available in the 3.x releases. They are scheduled for removal in the 4.0.0 major release of their respective subsystem. Migrate to the replacement before upgrading to 4.0.0.

## ZeroAudioVisual

| Obsolete symbol | Replacement |
| --- | --- |
| `AcousticWaveBuffer` | `ZeroAudio.Analysis.AcousticWaveBuffer` in `ZeroAudio.Core` |
| `VibrationMetrics` | `ZeroAudio.Analysis.VibrationMetrics` in `ZeroAudio.Core` |
| `WavCodec` | `ZeroAudio.Formats.WavCodec` in `ZeroAudio.Core` |
| `WindowType` | `ZeroAudio.Analysis.WindowType` in `ZeroAudio.Core` |
| `SpectrogramEngine` | `ZeroAudio.Analysis.SpectrogramEngine` in `ZeroAudio.Core` |
| `SpectrogramResult` | `ZeroAudio.Analysis.SpectrogramResult` in `ZeroAudio.Core` |
| `BearingGeometry` | `ZeroAudio.Analysis.BearingGeometry` in `ZeroAudio.Core` |
| `BearingFrequencies` | `ZeroAudio.Analysis.BearingFrequencies` in `ZeroAudio.Core` |
| `BearingFaultType` | `ZeroAudio.Analysis.BearingFaultType` in `ZeroAudio.Core` |
| `FaultDiagnosis` | `ZeroAudio.Analysis.FaultDiagnosis` in `ZeroAudio.Core` |
| `BearingDefectDetector` | `ZeroAudio.Analysis.BearingDefectDetector` in `ZeroAudio.Core` |

## ZeroGraphics

| Obsolete symbol | Replacement |
| --- | --- |
| `VectorMetrics` | `ZeroVector.Core.Metrics.VectorMetrics` |
| `VectorMetricType` | `ZeroVector.Core.Metrics.VectorMetricType` |
| `VectorSearchResult` | `ZeroVector.Core.Results.VectorSearchResult` |
| `FeatureVectorIndex` | `ZeroVector.Core.Indices.FlatVectorIndex` |

## ZeroSignal

| Obsolete symbol | Replacement |
| --- | --- |
| `VadDecision` | `ZeroAudio.Analysis.VadDecision` in `ZeroAudio.Core` |
| `VadDetector` | `ZeroAudio.Analysis.VadDetector` in `ZeroAudio.Core` |
| `AudioPacket` | `ZeroAudio.Streaming.AudioPacket` in `ZeroAudio.Core` |
| `AudioJitterBuffer` | `ZeroAudio.Streaming.AudioJitterBuffer` in `ZeroAudio.Core` |

## ZeroText

| Obsolete symbol | Replacement |
| --- | --- |
| `VnWordsOptions.UseNgan` | `VnWordsOptions.UseSouthernThousands` |
| `VnWordsOptions.UseLe` | `VnWordsOptions.UseSouthernZeroTens` |
| `VnWordsOptions.UseTu` | `VnWordsOptions.UseTuForFour` |
| `VietnameseSearchNormalizer` compatibility shim | `ZeroText.Normalization.VietnameseSearchNormalizer` |

## Tier 2 Horizontal Adapter Extraction (v4.0 Plan)

The following cross-subsystem bridge classes remain available without breaking changes in 3.x. In 4.0.0, they are planned to move into optional adapter packages so core subsystem packages do not require horizontal integrations:

- `ZeroStorage.Core.TimeSeries.TimeSeriesDataFrameBridge`
- `ZeroIoT.Bridges.IotDataFrameBridge`
- `ZeroIoT.Bridges.IotGorillaTsdbSink`

Consumers that need these integrations should reference the corresponding optional adapter package when upgrading to 4.0.0.
