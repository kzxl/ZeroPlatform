# Changelog

All notable changes to `ZeroInference` are documented in this file.

`ZeroInference` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `<VersionPrefix>` in `Directory.Build.props`, and releases
are published by pushing a `inference-v<VersionPrefix>` tag (override with `-p:InferenceVersion=X.Y.Z`).

## Unreleased

- Added `net10.0` test target framework.
- Audited `Microsoft.ML.OnnxRuntime 1.19.2`: 0 vulnerable packages.

## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
