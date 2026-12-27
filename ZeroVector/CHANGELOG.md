# Changelog

All notable changes to `ZeroVector` are documented in this file.

`ZeroVector` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `VectorVersion` in `Directory.Build.props`, and releases
are published by pushing a `vector-v<VersionPrefix>` tag (override with `-p:VectorVersion=X.Y.Z`).

## Unreleased


- Added `net10.0` target framework.
- Enabled `IsTrimmable` and `IsAotCompatible` on `net8.0+`.
## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
