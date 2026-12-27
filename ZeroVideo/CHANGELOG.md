# Changelog

All notable changes to `ZeroVideo` are documented in this file.

`ZeroVideo` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `<VersionPrefix>` in `Directory.Build.props`, and releases
are published by pushing a `video-v<VersionPrefix>` tag (override with `-p:VideoVersion=X.Y.Z`).

## Unreleased

- Added `net10.0` target framework.

- Fixed `VideoPlayer.EnqueueFrame` to return `true` when `FrameDropStrategy.DropOldest` drops the oldest frame and queues the new frame; invoked `FrameDropped` and disposed dropped frames outside `_lock`.
- Synchronized `VideoPlayer` state/config/counter properties and `Update()` under `_lock`; invoked `StateChanged` outside `_lock`; cleared `CurrentFrame` and disposed drained queue frames outside `_lock` in `Stop()`.
- Added `VideoPlayerRegressionTests` covering `DropOldest`, `DropNewest`, and concurrent stress safety.

## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
