# Changelog

All notable changes to `ZeroBus` are documented in this file.

`ZeroBus` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `BusVersion` in `Directory.Build.props`, and releases
are published by pushing a `bus-v<VersionPrefix>` tag (override with `-p:BusVersion=X.Y.Z`).

## Unreleased

- Added `net10.0` test coverage for CAN boundaries, CiA 402 transitions, and EtherCAT state handling.
## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
