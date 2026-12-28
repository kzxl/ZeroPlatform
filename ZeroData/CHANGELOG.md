# Changelog

All notable changes to `ZeroData` are documented in this file.

`ZeroData` is versioned independently from the umbrella `ZeroPlatform` release:
the single source of truth is `DataVersion` in `Directory.Build.props`, and releases
are published by pushing a `data-v<VersionPrefix>` tag (override with `-p:DataVersion=X.Y.Z`).

## Unreleased

- Split `ZeroSqlExecutor` into six cohesive partial files and added SQLite transaction, cancellation, streaming, and `CommandDefinition` coverage; pinned SQLite native bundle 3.0.3.
- Added `ZeroData.Sql`, `ZeroData.Sql.CodeGen`, and `ZeroData.Sql.Tests` to `ZeroPlatform.slnx`.
- Upgraded `ZeroData.Sql.CodeGen` packages (`MySqlConnector` 2.3.7 to 2.6.1, `Microsoft.Data.Sqlite` 9.0.0 to 9.0.11, and explicit `SQLitePCLRaw.bundle_e_sqlite3` 3.0.3) to eliminate known vulnerabilities (`GHSA-473q-m89c-ghf8`, `GHSA-2m69-gcr7-jv3q`).
- Resolved `CS8625` nullability annotations in `BulkOperations`, `CommandDefinition`, `EntityMaterializer`, `FastParameterBinder`, `ZeroSqlExecutor`, `JoinQuery`, and `DbProviderRegistry`.
- Added `net10.0` target framework.
## 3.1.0 — 2026-12-14

- Baseline version aligned with `ZeroPlatform` v3.1.0.
