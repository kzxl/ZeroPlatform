# Changelog

All notable changes to `ZeroTokenizer` are documented in this file.

`ZeroTokenizer` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `<VersionPrefix>` in `Directory.Build.props`, and releases
are published by pushing a `tokenizer-v<VersionPrefix>` tag (override with `-p:TokenizerVersion=X.Y.Z`).

## Unreleased

- Added `net10.0` test coverage for tokenizer edge cases and token-budget boundaries.
- Enabled `IsTrimmable` / `IsAotCompatible` on `net8.0+`.
- Audited `Microsoft.ML.OnnxRuntime 1.19.2`: 0 vulnerable packages.

## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
