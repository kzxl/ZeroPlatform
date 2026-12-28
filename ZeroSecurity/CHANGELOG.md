# Changelog

All notable changes to `ZeroSecurity` are documented in this file.

`ZeroSecurity` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `SecurityVersion` in `Directory.Build.props`, and releases
are published by pushing a `security-v<VersionPrefix>` tag (override with `-p:SecurityVersion=X.Y.Z`).

## Unreleased

- Added RFC/NIST cryptographic test vectors and targeted the test project at `net10.0`.

- Added `net10.0` target framework.
- Enabled `IsTrimmable` and `IsAotCompatible` on `net8.0+`.
## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
