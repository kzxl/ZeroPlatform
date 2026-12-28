# Changelog

All notable changes to `ZeroPipeline` are documented in this file.

`ZeroPipeline` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `<VersionPrefix>` in `Directory.Build.props`, and releases
are published by pushing a `pipeline-v<VersionPrefix>` tag (override with `-p:PipelineVersion=X.Y.Z`).

## Unreleased

- Decomposed `ZeroPipelineStudioControl` into palette, inspector, and execution partial classes.

- Added `net10.0` / `net10.0-windows` target frameworks.

- Converted `ZeroPipeline.UI` references to `ZeroUI.Core` and `ZeroUI.WinForms` into Dual-Mode MSBuild (`UseLocalZeroPlatform` + `ZeroUiPackageVersion`).

## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
