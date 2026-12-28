# Changelog

All notable changes to `ZeroMotion` are documented in this file.

`ZeroMotion` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `<VersionPrefix>` in `Directory.Build.props`, and releases
are published by pushing a `motion-v<VersionPrefix>` tag (override with `-p:MotionVersion=X.Y.Z`).

## Unreleased

- Added `net10.0` test coverage for S-curve limits, kinematics, and malformed URDF input.

## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
