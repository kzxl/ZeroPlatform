# Changelog

All notable changes to `ZeroTwin3D` are documented in this file.

`ZeroTwin3D` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `<VersionPrefix>` in `Directory.Build.props`, and releases
are published by pushing a `twin3d-v<VersionPrefix>` tag (override with `-p:Twin3DVersion=X.Y.Z`).

## Unreleased

- Added `net10.0` test target framework.
- Added `net10.0` target framework and fixed `xUnit2013` warnings in `UrdfAndObbTests.cs`.

## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
