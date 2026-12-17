# ADR-002: Target .NET 10

Status: Accepted
Date: 2026-12-11
Author: Claude (drafted)
Deciders: project owner

## Context

- The project targeted .NET 8, which went out of support on 10 November 2026.
- The development machine only has the .NET 10 SDK, so the 8.0 SDK pin blocked local builds.
- .NET 10 is an LTS release supported to November 2028; .NET 11 exists but is a short-term release.
- ActressMAS's core runs on both; only its distribution code (`BinaryFormatter`) is affected.

## Decision

- The app and `lib/ActressMas` target `net10.0`. The SDK comes from mise (`dotnet = "10"`, see
  [ADR-003](ADR-003-mise-and-fnox.md)); `global.json` accepts any 10.0.x SDK
  (`10.0.100`, `rollForward: latestFeature`). Docker images use `sdk:10.0` / `runtime:10.0`.
- Packages are aligned on the 10.x line. `Serilog.AspNetCore` was replaced by `Serilog` +
  `Serilog.Sinks.Console`, and unused DependencyInjection and UserSecrets packages were removed.
- The native SQLite library is pinned to `SQLitePCLRaw.lib.e_sqlite3` 2.1.14 because earlier
  versions are affected by CVE-2025-6965.
- C# 14 features are allowed but are not a house style.

## Alternatives considered

- **Stay on .NET 8:** `BinaryFormatter` could be re-enabled with a flag, but the runtime gets no
  more security fixes, for the whole thesis.
- **.NET Framework 4.7.2/4.8** (what ActressMAS upstream targets): Windows-only, no Linux Docker,
  no modern C#.
- **.NET 11:** newer, but short support.

## Consequences

- ✅ Supported runtime until November 2028; host builds work again.
- ❌ ActressMAS distribution is unusable until `BinaryFormatter` and `Thread.Abort` are replaced
  (open decision D3, [backlog](../backlog.md#d3-distribution-and-mobile-agents)).
