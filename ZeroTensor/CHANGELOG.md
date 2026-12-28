# Changelog

All notable changes to `ZeroTensor` are documented in this file.

`ZeroTensor` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `TensorVersion` in `Directory.Build.props`, and releases
are published by pushing a `tensor-v<VersionPrefix>` tag (override with `-p:TensorVersion=X.Y.Z`).

## Unreleased

- Added `NumericalPropertyAndBoundaryTests` and targeted `ZeroTensor.Tests` at `net10.0`.

- Added `net10.0` target framework.
- Enabled `IsTrimmable` and `IsAotCompatible` on `net8.0+`.
## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
