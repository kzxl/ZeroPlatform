# Changelog

All notable changes to `ZeroText` are documented in this file.

`ZeroText` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `TextVersion` in `Directory.Build.props`, and releases
are published by pushing a `text-v<VersionPrefix>` tag (override with `-p:TextVersion=X.Y.Z`).

## Unreleased

- Moved the `ZeroText` solution folder to Tier 0 (`/00_L0_CoreFoundation/ZeroText/`) in `ZeroPlatform.slnx`.
- Added `net10.0` target framework.
- Enabled `IsTrimmable` and `IsAotCompatible` on `net8.0+`.
## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
