# Changelog

All notable changes to `ZeroCharts` are documented in this file.

`ZeroCharts` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `<VersionPrefix>` in `Directory.Build.props`, and releases
are published by pushing a `charts-v<VersionPrefix>` tag (override with `-p:ChartsVersion=X.Y.Z`).

## Unreleased

- Decomposed `ZeroChartControl` into layout, rendering, and interaction partial classes.

- Added `net10.0-windows` target framework.

## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
