# Changelog

All notable changes to `ZeroDocuments` are documented in this file.

`ZeroDocuments` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `<VersionPrefix>` in `Directory.Build.props`, and releases
are published by pushing a `documents-v<VersionPrefix>` tag (override with `-p:DocumentsVersion=X.Y.Z`).

## Unreleased

- Added `net10.0` test target framework.
- Removed the redundant `System.IO.Compression` package reference for `netstandard2.0` to eliminate NU1510.

- Added `net10.0` target framework.

## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
