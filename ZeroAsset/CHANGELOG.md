# Changelog

All notable changes to `ZeroAsset` are documented in this file.

`ZeroAsset` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `AssetVersion` in `Directory.Build.props`, and releases
are published by pushing a `asset-v<VersionPrefix>` tag (override with `-p:AssetVersion=X.Y.Z`).

## Unreleased
- Hardened variant detection so zero copy indices are treated as master assets.
- Added cache key boundary and variant/comparer edge case coverage; added `net10.0` to the test project targets.
- Added `ZeroAsset` and `ZeroAsset.Tests` to `ZeroPlatform.slnx`.
- Added `net10.0` target framework.
## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
