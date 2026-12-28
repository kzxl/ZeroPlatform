# Changelog

All notable changes to `ZeroStorage` are documented in this file.

`ZeroStorage` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `StorageVersion` in `Directory.Build.props`, and releases
are published by pushing a `storage-v<VersionPrefix>` tag (override with `-p:StorageVersion=X.Y.Z`).

## Unreleased
- Added `net10.0` test target framework.
- Enabled `IsTrimmable` and `IsAotCompatible` on `net8.0+`.
## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
