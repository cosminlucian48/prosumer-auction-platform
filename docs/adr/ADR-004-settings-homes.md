# ADR-004: appsettings.json holds the model, fnox the environment, Compose the container values

Status: Accepted
Date: 2026-12-11
Author: Claude (drafted)
Deciders: project owner

## Context

The same values (Seq URL, database path) were defined in three places: code defaults,
`appsettings.json` and `fnox.toml`. Moving everything into fnox was considered.

## Decision

| Home | Holds |
|---|---|
| `appsettings.json` | **The simulated model**: `Simulation`, `Battery`, `Prosumers` |
| `fnox.toml` | **The environment**: `DOTNET_ENVIRONMENT`, `Seq__Url`, `Database__Path`, secrets |
| `docker-compose.yml` | **Container values** defined by the Compose services themselves (`Seq__Url` = `http://seq:80`, the database path inside the container) |
| Code defaults (`Services/SimulationSettings.cs`) | A fallback for every key, so a plain `dotnet run` or a debugger works without fnox |
| `fnox.local.toml` (git-ignored) | Personal overrides |

Details: [features/configuration.md](../features/configuration.md).

## Alternatives considered

- **Everything in fnox:** fnox values are flat environment variables. The household list would
  become dozens of `Prosumers__0__…` lines; nothing would run without fnox; Compose would have to
  list every key.
- **Container values from fnox profiles:** possible, but `docker compose up` without fnox would
  break, and the values describe the Compose setup itself.

## Consequences

- ✅ Experiment scenarios are versioned, structured JSON; environment and secrets stay separate.
- ❌ Someone reading only `appsettings.json` doesn't see the environment keys; the configuration page
  lists them all.
