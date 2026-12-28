# Changelog

All notable changes to `ZeroCompression` are documented in this file.

`ZeroCompression` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `CompressionVersion` in `Directory.Build.props`, and releases
are published by pushing a `compression-v<VersionPrefix>` tag (override with `-p:CompressionVersion=X.Y.Z`).

## Unreleased

- Added `CodecHardeningAndBenchmarkTests` (empty/1-byte round-trips, truncation, `PayloadCrypto` tamper rejection, benchmark smoke run).

- Added `net10.0` target framework.
## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
