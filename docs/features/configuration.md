# Configuration and secrets

## What it does

Collects all settings into `SimulationSettings` (`Services/SimulationSettings.cs`), validates them,
and keeps secrets encrypted. Why settings live where they do: [ADR-004](../adr/ADR-004-settings-homes.md);
tooling: [ADR-003](../adr/ADR-003-mise-and-fnox.md).

## Where settings live

| Where | What | Why there |
|---|---|---|
| `appsettings.json` | **The model**: `Simulation`, `Battery`, `Prosumers`; and the run's labels: `Run` | What is simulated; structured and versioned with the code |
| `fnox.toml` | **The environment**: `DOTNET_ENVIRONMENT`, `Seq__Url`, `Database__Path`, secrets | Where and how it runs; injected as environment variables by the mise tasks |
| `docker-compose.yml` | Container values: `Seq__Url` = `http://seq:80`, `Database__Path` = `/src/data/gecad-community.db`, `Run__OutputFolder` empty | Defined by the Compose setup itself |
| Code defaults | A default for every key (`http://localhost:5341`, `./data/gecad-community.db`, …) | A plain `dotnet run` or a debugger works without fnox |
| `fnox.local.toml` | Personal overrides (git-ignored) | Only your machine |

**Precedence** (later wins): `appsettings.json` → `appsettings.{DOTNET_ENVIRONMENT}.json`
(optional, git-ignored) → environment variables. Environment variables use the .NET nested-key
syntax: `Simulation__Days=2` sets `Simulation:Days`.

## Keys

| Key | Default | Meaning |
|---|---|---|
| `Simulation:Days` | 1 | Length of the run (× 96 ticks) |
| `Simulation:Mechanism` | `baseline` | How households are coordinated; only `baseline` exists so far |
| `Simulation:PriceDay` | `median-spread` | Whose market prices to use: `small-spread`, `median-spread` or `large-spread` |
| `Simulation:ElectricCars` | `true` | Whether dataset households have their electric car; adds `-cars` to the scenario |
| `Simulation:CableLimitKw` | 400 | Most power the shared cable may carry, in either direction |
| `Simulation:OverloadEurPerKWh` | 0.5 | Extra charge per kWh above the limit ([ADR-009](../adr/ADR-009-money-flows-and-valuation.md)) |
| `Simulation:DelayAfterTurnMs` | 0 | Real-time pause per turn, only to watch a run |
| `Simulation:HouseholdIds`, `Prosumers`, `Battery` | — | Which households and batteries; see [community.md](community.md#configuration) |
| `Run:Scenario` | `normal-day` | Label; with the price day, the experiment in MLflow. Letters, digits, `-` and `_` |
| `Run:Name` | empty = the mechanism | Label; part of the run folder's name. Letters, digits, `-` and `_` |
| `Run:OutputFolder` | `./runs` | Where run folders go; empty = don't write them |
| `Seq:Url` | `http://localhost:5341` | Log sink |
| `Database:Path` | `./data/gecad-community.db` | Simulation database |

Invalid values stop the run with a `Config error:` message.

## Secrets

Secrets are age-encrypted in `fnox.toml` and decrypted with a personal key
(`~/.config/fnox/age.txt`, never committed). None are needed yet.

```bash
mise x -- fnox set NAME       # add or change a secret (prompts; the value is never echoed)
mise x -- fnox check          # every value resolves; prints nothing secret (= mise run secrets-check)
mise x -- fnox get NAME       # print one value
mise x -- fnox list           # names and providers, no values
```

**Rules:**

- Never put secrets in `appsettings*.json`, `docker-compose.yml` or docs.
- Back up the age key; losing it means setting every secret again.
- Giving someone access: add their public key to `recipients`, then `fnox reencrypt -p age`.
  Removing access: also rotate the secrets themselves.

## Where to put a new setting

1. A secret → `fnox set NAME`.
2. Part of the simulated model → `appsettings.json` (and a default in `SimulationSettings`).
3. About the environment (name, endpoint, path) → a plain value in `fnox.toml`; container values in
   `docker-compose.yml`.
4. Only for your machine → `fnox.local.toml`.
