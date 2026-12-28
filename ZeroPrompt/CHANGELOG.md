# Changelog

All notable changes to `ZeroPrompt` are documented in this file.

`ZeroPrompt` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `<VersionPrefix>` in `Directory.Build.props`, and releases
are published by pushing a `prompt-v<VersionPrefix>` tag (override with `-p:PromptVersion=X.Y.Z`).

## Unreleased

- Added `net10.0` test target framework.
- Added `net10.0` target framework and enabled `IsTrimmable` / `IsAotCompatible` on `net8.0+`.

## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
