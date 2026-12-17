# EPIC-01: Project Configuration & Secrets Management

**Status**: Completed (2026-04-16)

## Summary

Harden the project's configuration layer: upgrade the target framework, introduce
environment-specific settings files, add proper secrets handling (no DB path or Seq URL
baked into source), and surface prosumer capability profiles through configuration so
that no code changes are needed to run a different prosumer composition.

## Motivation

- `net6.0` is end-of-life; SDK emits warnings on every build. `net8.0` LTS is already
  available and the project's Docker image can support it.
- `appsettings.json` is committed to source control. If it ever contains connection
  strings or API keys that have to vary per environment, those values would leak.
- `DB_PATH` and `SEQ_URL` are injected as raw Docker env vars with no typed validation
  or fallback documentation. Adding a second environment (e.g. CI, staging) becomes
  error-prone.
- Prosumer composition (how many, which components) is entirely in C# code today (World.cs).
  It cannot be changed without recompiling.

## Subtasks (in recommended implementation order)

| Task | Title | Priority | Complexity |
|------|-------|----------|------------|
| [TASK-06](TASK-06-dotnet-framework-upgrade.md) | Upgrade Target Framework to .NET 8 | Medium | Low |
| [TASK-08](TASK-08-secrets-configuration-management.md) | Secrets & Environment Variable Hardening | High | Medium |
| [TASK-07](TASK-07-prosumer-capability-configuration.md) | Prosumer Capability Configuration | Medium | Medium |

## Definition of Done

- [x] Project targets `net8.0`; build emits zero EOL warnings.
- [x] No sensitive value (DB path, Seq URL, future credentials) lives in committed
      `appsettings.json`.
- [x] `appsettings.Development.json` (gitignored) pattern in place for local overrides.
- [x] All external config values validated at startup with clear error messages.
- [x] Prosumer composition (count + per-prosumer capability flags) driven from config.
- [x] `docker-compose.yml` documents every env var with an inline comment.

## Validation Snapshot (2026-04-16)

- TASK-06: ✅ Completed and validated (`net8.0`, SDK pinned in `global.json`, Docker images on .NET 8).
- TASK-08: ✅ Completed and validated (typed `Seq:Url` / `Database:Path`, env layering, user secrets in debug).
- TASK-07: ✅ Completed and validated. Per-prosumer heterogeneous `Prosumers` list implemented with:
  - Lazy loading and caching in `GetProsumerDefinitions()`
  - Per-prosumer Name, Capabilities, and HasAuction configuration
  - Strong validation (no duplicates, HasLoad mandatory)
  - Startup loop driven from configured prosumer list
  - Build: 0 errors, 12 pre-existing warnings

## Dependencies

- TASK-07 feeds EPIC-02: the capability config produced here drives which component
  agents `World.AddProsumer` spawns, which is the foundation for TASK-01 dynamic readiness.
