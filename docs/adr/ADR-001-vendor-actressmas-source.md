# ADR-001: Vendor the ActressMAS 3.1 source instead of a DLL

Status: Accepted
Date: 2026-12-11
Author: Claude (drafted)
Deciders: project owner

## Context

- The project used a root `ActressMas.dll`: a v3.0 build that matched neither official binary, so
  nobody could say exactly which code it contained.
- ActressMAS 3.1 is the latest release. It fixes an observables race, makes `RandomAgent()` use the
  seeded `Random`, and lets `Remove(agent)` accept `null`. The public API used here is unchanged.
- Debugging turn order and message timing, and possible framework extensions for the thesis
  (e.g. a turn-start hook), need the source.
- The distribution code (`ContainerServer/`, `ClientServer/`) uses `BinaryFormatter` and
  `Thread.Abort`, which fail on modern .NET. It can only be fixed with the source in hand.

## Decision

- The **unmodified** ActressMAS 3.1 source lives in `lib/ActressMas/`, built by our own SDK-style
  project that targets the same framework as the app. The app references it as a project.
- Upstream files keep their headers. Any change is marked `// PROSUMER-CHANGE: <reason>` and listed
  in [`lib/ActressMas/README.md`](../../lib/ActressMas/README.md) (rules:
  [`lib/ActressMas/AGENTS.md`](../../lib/ActressMas/AGENTS.md)). Prefer subclassing over editing.
- The distribution code is kept, compiles, and is unused. Its obsolete-API warnings are suppressed
  in `ActressMas.csproj`. Making it work is open decision D3 ([backlog](../backlog.md#d3-distribution-and-mobile-agents)).
- The app project excludes `lib/**` (and the local `actress-mas-docs/**`) from its default globs.

## Alternatives considered

- **Swap to the official v3.1 DLL:** five minutes, but no debugging into the framework and no way
  to fix the distribution code.
- **Keep the v3.0 DLL:** unknown build, misses the 3.1 fixes.

## Consequences

- ✅ The framework can be read, debugged and extended; the distribution code is fixable if needed.
- ✅ It builds for whatever .NET version the app uses ([ADR-002](ADR-002-target-dotnet-10.md)).
- ❌ About 5,400 lines of third-party code in the repo; warnings suppressed in unused code.
- ❌ Licence ambiguity: upstream `LICENSE` is Apache 2.0, file headers say GPL (open decision D6,
  [backlog](../backlog.md#d6-actressmas-licence)).
