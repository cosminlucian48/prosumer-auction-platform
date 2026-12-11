# ActressMAS 3.1 (vendored source)

The ActressMAS multi-agent framework by Florin Leon, included as source instead of a DLL
(decision D1 in [`docs/actressmas/open-decisions.md`](../../docs/actressmas/open-decisions.md)).

| | |
|---|---|
| Upstream | <https://github.com/florinleon/ActressMas> |
| Version | 3.1 (`Info.Version = "ActressMas Version 3.1"`) |
| Taken from | `ActressMAS v3.1/Source Code and Examples/ActressMas Framework/ActressMas/`, upstream commit of 2026-02-20 |
| Paper | Leon, F. *ActressMAS, a .NET Multi-Agent Framework Inspired by the Actor Model*. Mathematics 2022, 10(3), 382. doi:10.3390/math10030382 |
| Licence | The repository `LICENSE` is Apache 2.0, while the file headers say GNU GPL (open decision D6). Keep both as they are |

## What is here

- `Agents/`, `Info.cs`: the framework core (`Agent`, `EnvironmentMas`, `Message`, observables).
- `ContainerServer/`, `ClientServer/`: distribution and mobile agents. They compile but are
  **not usable on .NET 9+** (this project targets .NET 10), because they serialise with `BinaryFormatter`
  (disabled by default on .NET 8, removed in .NET 9). Using them means replacing `BinaryFormatter` in
  `ContainerServer/ContainerMessage.cs`, and `Thread.Abort` in `ClientServer/SocketServerLib/AbstractThread.cs`,
  which throws on modern .NET (decision D3). Their obsolete-API warnings are suppressed in `ActressMas.csproj`.
- `Properties/AssemblyInfo.cs`: upstream assembly attributes (version 3.1.0.0).
- `ActressMas.csproj`: **ours**. An SDK-style project replacing upstream's .NET Framework 4.7.2
  project file; it changes nothing in the code.

## Rules for changing this code

1. The `.cs` files are **unmodified** upstream code. Keep it that way unless a change is a deliberate,
   agreed extension.
2. If you change a file, keep its original header, mark the change with a `// PROSUMER-CHANGE: <reason>`
   comment, and add a row to the table below. The thesis has to be able to name every change.
3. Prefer extending from the outside (subclass `Agent`/`EnvironmentMas`) over editing this folder.

## Changes from upstream

| File | Change | Why | Date |
|---|---|---|---|
| — | none | — | — |
