# Changelog

All notable changes to `ZeroLlm` are documented in this file.

`ZeroLlm` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `<VersionPrefix>` in `Directory.Build.props`, and releases
are published by pushing a `llm-v<VersionPrefix>` tag (override with `-p:LlmVersion=X.Y.Z`).

## Unreleased

- Added `net10.0` test coverage for sampler, GGUF parser, and paged KV-cache boundaries.
- Audited `Microsoft.ML.OnnxRuntime 1.19.2`: 0 vulnerable packages.

## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
