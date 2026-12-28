# Changelog

All notable changes to `ZeroAgent` are documented in this file.

`ZeroAgent` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `<VersionPrefix>` in `Directory.Build.props`, and releases
are published by pushing a `agent-v<VersionPrefix>` tag (override with `-p:AgentVersion=X.Y.Z`).

## Unreleased

- Added `net10.0` target framework.
- Added `ZeroAgent.ZeroUI` package: a bidirectional AI seam bridge between ZeroAgent and
  `ZeroUI.Core.AiMl.IZeroAiClient`.
  - `ZeroAgentAiClientAdapter` exposes an `ILlmClient` (plus optional `ITextEmbedder`) as
    `IZeroAiClient`, with system prompt and tool declaration assembly, `ToolCallParser`-based
    tool call extraction, `MaxPromptChars` guardrail, schema-guided structured output healed by
    `JsonGrammarAutoHealer`, native or simulated chunked streaming, and embeddings.
  - `ZeroAiClientLlmAdapter` exposes any `IZeroAiClient` as an `ILlmClient`.
  - `ZeroUI.Core` is referenced in dual mode: project reference when `UseLocalZeroPlatform=true`,
    otherwise package reference at `$(ZeroUiPackageVersion)` (default `3.1.0`).
- Test project now targets `net8.0;net10.0` and covers the new adapters.

## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
