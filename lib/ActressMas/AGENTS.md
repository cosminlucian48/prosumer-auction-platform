# AGENTS.md — lib/ActressMas

Vendored ActressMAS 3.1 source ([ADR-001](../../docs/adr/ADR-001-vendor-actressmas-source.md)).
Provenance and the change log: [README.md](README.md).

1. The `.cs` files are **unmodified** upstream code. Don't edit them unless the owner agreed to a
   deliberate extension.
2. A change keeps the file's original header, is marked `// PROSUMER-CHANGE: <reason>`, and gets a
   row in the "Changes from upstream" table in [README.md](README.md). The thesis must be able to
   name every change.
3. Prefer extending from the outside (subclass `Agent` / `EnvironmentMas`) over editing this folder.
4. `ActressMas.csproj` is ours (SDK-style, same target framework as the app); changing it is normal
   project work.
5. The distribution code (`ContainerServer/`, `ClientServer/`) compiles but is unused and doesn't
   work on .NET 10 (open decision [D3](../../docs/backlog.md#d3-distribution-and-mobile-agents)).
