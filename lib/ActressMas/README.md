# ActressMAS 3.1 (vendored source)

The ActressMAS multi-agent framework by Florin Leon, included as source instead of a DLL
([ADR-001](../../docs/adr/ADR-001-vendor-actressmas-source.md)). Rules for changing it: [AGENTS.md](AGENTS.md).

| | |
|---|---|
| Upstream | <https://github.com/florinleon/ActressMas> |
| Version | 3.1 (`Info.Version = "ActressMas Version 3.1"`) |
| Taken from | `ActressMAS v3.1/Source Code and Examples/ActressMas Framework/ActressMas/`, upstream commit of 2026-02-20 |
| Paper | Leon, F. *ActressMAS, a .NET Multi-Agent Framework Inspired by the Actor Model*. Mathematics 2022, 10(3), 382. doi:10.3390/math10030382 |
| Licence | The repository `LICENSE` is Apache 2.0, while the file headers say GNU GPL. Keep both as they are (open decision [D6](../../docs/backlog.md#d6-actressmas-licence)) |

## What is here

- `Agents/`, `Info.cs`: the framework core (`Agent`, `EnvironmentMas`, `Message`, observables).
- `ContainerServer/`, `ClientServer/`: distribution and mobile agents. They compile but are
  **not usable on .NET 9+** (this project targets .NET 10), because they serialise with `BinaryFormatter`
  (disabled by default on .NET 8, removed in .NET 9). Using them means replacing `BinaryFormatter` in
  `ContainerServer/ContainerMessage.cs`, and `Thread.Abort` in `ClientServer/SocketServerLib/AbstractThread.cs`,
  which throws on modern .NET (open decision [D3](../../docs/backlog.md#d3-distribution-and-mobile-agents)). Their obsolete-API warnings are suppressed in `ActressMas.csproj`.
- `Properties/AssemblyInfo.cs`: upstream assembly attributes (version 3.1.0.0).
- `ActressMas.csproj`: **ours**. An SDK-style project replacing upstream's .NET Framework 4.7.2
  project file; it changes nothing in the code.

## Changes from upstream

| File | Change | Why | Date |
|---|---|---|---|
| — | none | — | — |
