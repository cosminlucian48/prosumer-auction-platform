# 05 — Versions, Platform, and .NET / C# Recommendations

## What is in `actress-mas-docs/`

A git-ignored local mirror of <https://github.com/florinleon/ActressMas>, plus the paper and a
copy of the manual. It was checked on 2026-12-11 and is identical to upstream `HEAD` (last
upstream commit 2026-02-20, "ActressMAS-PyLite"), apart from line endings in three `.sln` files.

| Item | Content |
|---|---|
| `ActressMas-master/ActressMAS v2.1/` | Old API: `ConcurrentAgent`/`TurnBasedAgent`, `ConcurrentEnvironment`/`TurnBasedEnvironment`, an F#-style `MailboxProcessor` port with `Receive`/`TryReceive`/`ReplyChannel`. Examples C00–C11 (concurrent) and T00–T11 (turn-based). PDF manual |
| `ActressMas-master/ActressMAS v3.0/` | Unified `Agent` + `EnvironmentMas(parallel)`, observables, `RunnableMas`, E00–E14/E20/E30. The version described in the paper (Dec 2021) and in the CHM/PDF manual |
| `ActressMas-master/ActressMAS v3.1/` | **Latest.** Same API minus `RunnableMas`. Bug-fix and perf changes in `EnvironmentMas`/`AgentCollection`. New examples E15 Fictitious Play, E16 Replicator Dynamics, SkynetNumeric. DLL, XML docs, and CHM+PDF manual included |
| `ActressMas-master/ActressMAS-PyLite/` | Single-file Python port (`ActressMas.py`): sequential only, no observables, no distribution. `send_obj`/`broadcast_obj` instead of overloads. 20 ported examples |
| `ActressMas-master/Docs/*.pdf` | Lecture notes: actor model, reactive, BDI, LRTA*, Shapley, auctions, yellow pages, Zeuthen, Contract Net (FIPA), mechanism design (VCG/Clarke), IPD |
| `mathematics-10-00382.{pdf,epub,xml}` | The reference paper (cite this in the thesis) |
| `ActressMasManual.chm` (root) | Byte-identical to the v3.0 and v3.1 CHM manuals (v3.0 API). Redundant copy |

### v3.0 → v3.1 diff (complete)

- `RunnableMas` deleted. `Container.RunMas(EnvironmentMas env)` now just calls `env.Start()` on a new thread.
- `AgentCollection`: `TryGetValue` added. `Remove` returns `bool`.
- `EnvironmentMas.RandomAgent()` delegates to the seeded `_rand` (it used to create `new Random()` per call).
- `EnvironmentMas.Remove(Agent)`: `null`-tolerant and no longer throws "does not exist" in sequential mode.
- Observable scan: `TryGetValue` instead of `ContainsKey` + indexer, which removes a race.
- Sequential and parallel `RunTurn` rewritten with arrays (less allocation). Semantics unchanged.
- Version strings and copyright (2018–2026).

`Agent.cs`, `Message.cs`, `AgentState.cs` and `ObservableAgent.cs` are functionally identical between 3.0 and 3.1.

## Target frameworks

| Artifact | Targets |
|---|---|
| ActressMas.dll 3.0 / 3.1 | **.NET Framework 4.7.2**, old-style (non-SDK) csproj, C# 7.x features only, references `System.Windows.Forms`/`System.Drawing` (not used by the core classes) |
| Examples | .NET Framework 4.7.2, Visual Studio 2017+. GUI examples use WinForms (Windows-only) |
| This project | `net10.0` since 2026-12-11 ([ADR-002](../adr/ADR-002-target-dotnet-10.md); SDK via mise, `global.json` 10.0.x, Docker `sdk:10.0`/`runtime:10.0`), building the vendored v3.1 source in `lib/ActressMas/` (SDK-style project, same target framework) through a `ProjectReference`. Until 2026-12-11 it consumed a net472 v3.0 DLL through a `HintPath` |

### Does a .NET Framework 4.7.2 DLL work on .NET 8/10?

**For local simulations, yes.** The core classes only use `System.Collections.Concurrent`,
`System.Threading.Tasks.Parallel`, `System.Linq`, and `dynamic` (`Microsoft.CSharp`), which
are all available on modern .NET through the framework-compatibility shim. The project already
runs this way on `net8.0`.

What does **not** work on modern .NET without source changes:

| Feature | .NET 8 | .NET 9 / 10 |
|---|---|---|
| Agents, environment, messages, observables, Memory | ✅ | ✅ |
| `Container`/`Server` connection | ✅ (sockets) | ✅ |
| `Move()` and remote messages (`BinaryFormatter`) | ❌ throws unless `EnableUnsafeBinaryFormatterSerialization=true` | ❌ `BinaryFormatter` removed |
| WinForms example GUIs | Windows only | Windows only |

Verified on 2026-12-11: the v3.1 DLL loads and runs on .NET 10. A smoke test exercised turns,
message latency, self-messages, removal and exceptions. This project also compiles against its
v3.0 DLL with the .NET 10 SDK. The `BinaryFormatter` rows were not run; they follow from the
.NET breaking changes.

## Recommendations

### .NET version → **.NET 10 (LTS)**

> **Done ([ADR-002](../adr/ADR-002-target-dotnet-10.md), 2026-12-11).** The project targets `net10.0`. The notes below are kept as background.

- .NET 8 LTS (current target) **went out of support on 10 November 2026**, as did .NET 9 (STS).
  The project now runs on an unsupported runtime.
- .NET 10 LTS (released November 2025) is supported until **November 2028**.
- The migration is mechanical: `net8.0` → `net10.0`, `global.json` SDK `10.0.x`, Docker
  images `sdk:10.0` / `runtime:10.0`, and bump `Microsoft.Extensions.*` packages to 10.x
  (the project already mixes `Microsoft.Extensions.AI` 9.5 and `.AI.OpenAI` 10.3, so
  aligning them is worth doing anyway).
- .NET 8 still builds and runs, but it gets no more security fixes. The host machine only
  has the .NET 10 SDK, so the 8.0.x pin in `global.json` already blocks local builds.

### C# version → **C# 14** (the .NET 10 default; C# 12 on .NET 8)

Features that pay off for ActressMAS code:

| Feature | Use |
|---|---|
| `record` / `record struct` (C# 9/10) | Immutable message payloads (avoids the shared `ContentObj` hazard) |
| Pattern matching `switch` on `ContentObj` | Replaces `Parse` + `switch(action)` |
| Primary constructors (C# 12) | Concise agent classes: `class BatteryAgent(string owner, double capacity) : Agent` |
| Collection expressions (C# 12) | `List<string> receivers = [a, b, c];` |
| `required`/`init` members | Config objects for agents |
| Nullable reference types (already enabled) | Note that ActressMAS itself is not annotated, so `Environment`, `Content` and `ContentObj` can be `null` |

### How to consume ActressMAS → vendor the 3.1 source (recommended) or swap the DLL (minimum)

> **Done ([ADR-001](../adr/ADR-001-vendor-actressmas-source.md), 2026-12-11):** the source lives in `lib/ActressMas/`; its `README.md` lists the
> provenance and the rules for changing it. The options below are kept as background.

**Minimum (5 minutes):** replace `/ActressMas.dll` with
`actress-mas-docs/ActressMas-master/ActressMAS v3.1/ActressMas Dll/ActressMas.dll` and
copy `ActressMas.xml` next to it for IntelliSense.

**Recommended for a long, complex project:** add the 3.1 source as an SDK-style project:

```xml
<!-- src/ActressMas/ActressMas.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>   <!-- or netstandard2.0 to stay neutral -->
    <Nullable>disable</Nullable>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
  </PropertyGroup>
  <!-- include Agents/*.cs, Info.cs; exclude ContainerServer/** and ClientServer/** unless mobility is needed -->
</Project>
```

Benefits: you can step into the framework in the debugger, and you get small, documented
extension points that the thesis can describe as contributions. Examples: a dead-letter hook in
`Environment.Send`, a `TurnStarted` hook, an `IRandomSource`, a deterministic parallel mode
that double-buffers messages until the end of the turn, typed `Observables`, and
`System.Text.Json` for containers. Keep changes minimal and isolated, and note them in the thesis.

### License note

The repository's `LICENSE` file is **Apache 2.0**, but every source file header says **GNU GPL**.
For academic use with attribution both are fine. If you vendor and modify the source, keep the
headers, cite the paper and the GitHub URL (`https://github.com/florinleon/ActressMas`), and
mention the discrepancy if you publish your code. Asking the author which license applies would
settle it.

### Execution settings for this project

| Scenario | Settings |
|---|---|
| Thesis experiments and comparisons | `new World(noTurns: horizon, delayAfterTurn: 0, randomOrder: true, rand: new Random(seed), parallel: false)`, turn-driven clock, seeded per-agent RNGs, data preloaded |
| Debugging a protocol | `randomOrder: false, parallel: false`, coordinator added last |
| Live dashboard demo | `delayAfterTurn: 200–1000`, sequential or parallel. Time still from turns |
| Scale test (1k+ prosumers) | `parallel: true` once agents are free of shared state. Avoid broadcast storms and O(n²) observables |
