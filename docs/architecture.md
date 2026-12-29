# Architecture

The simulation is a multi-agent system on ActressMAS 3.1 ([ADR-001](adr/ADR-001-vendor-actressmas-source.md)):
households with separate component agents, one grid agent, and a tick agent as the clock, running
turn by turn in a single process ([ADR-005](adr/ADR-005-simplified-core.md)). Framework behaviour
is documented in [actressmas/](actressmas/README.md). Where the design is going:
[thesis-direction.md](thesis-direction.md).

## Components

```mermaid
flowchart LR
    subgraph Run["Process: Program.cs"]
        Settings["SimulationSettings<br/>(appsettings + env)"]
        Community["Community<br/>(which households)"]
        World["World<br/>(EnvironmentMas)"]
        subgraph Agents["Agents"]
            Tick["TickAgent<br/>tick"]
            Grid["GridAgent<br/>grid"]
            subgraph H["Household N"]
                P["ProsumerAgent<br/>prosumerN"]
                L["Load agent"]
                G["Generator agent"]
                B["Battery agent"]
                C["Car agent"]
            end
        end
    end
    DB[("data/gecad-community.db<br/>SQLite, read-only")]
    Seq["Seq<br/>(logs)"]
    Settings --> Community --> World --> Agents
    Community --> DB
    L --> DB
    G --> DB
    Grid --> DB
    Agents -. Serilog .-> Seq
```

| Component | Code | Role |
|---|---|---|
| Entry point | `Program.cs` | Loads settings, sets up logging, builds the community and the world, runs to the end |
| Settings | `Services/SimulationSettings.cs` | All configuration and its validation ([features/configuration.md](features/configuration.md)) |
| Community | `Services/Community.cs` | Which households take part, with their components and batteries ([features/community.md](features/community.md)) |
| World | `World.cs` | The `EnvironmentMas`: adds the agents, sets the turn horizon, logs the end summaries ([features/simulation-run.md](features/simulation-run.md)) |
| Tick agent | `Agents/Support/TickAgent.cs` | The clock: one tick per turn |
| Household agent | `Agents/Prosumer/ProsumerAgent.cs` | Collects readings and settles each tick ([features/energy-settlement.md](features/energy-settlement.md)) |
| Components | `Agents/Prosumer/Components/` | Load and generator agents (shared base `ProsumerReadingAgent`) read the database; the car agent charges on arrival; the battery agent owns the state of charge |
| Grid agent | `Agents/Grid/GridAgent.cs` | Bills each household's import and export with its tariff; keeps totals |
| Market prices | `Services/MarketDay.cs` | The day-ahead prices of the chosen price day, read once before the run |
| Results | `Services/RunRecorder.cs`, `Services/RunFolder.cs`, `tools/log_run.py` | Collect what households and the grid report per tick, write the run folder after the run, copy it to MLflow ([features/results.md](features/results.md)) |
| Central optimum | `tools/optimum.py` | The ideal result for a recorded baseline, outside the agents ([features/central-optimum.md](features/central-optimum.md)) |
| Data access | `DatabaseConnections/DatabaseConnection.cs` | Read-only SQLite queries by household and period ([features/simulation-data.md](features/simulation-data.md)) |
| Names and messages | `Constants/AgentNames.cs`, `Constants/MessageTypes.cs` | Every agent name and message action |
| Helpers | `Utils/Utils.cs`, `Utils/MasLog.cs` | Periods, invariant number formatting and parsing; structured logging |

## Agents and names

| Agent | Name | Does |
|---|---|---|
| Tick | `tick` | Broadcasts `tick n` once per turn until the last tick |
| Grid | `grid` | Bills each household's import/export with its tariff for tick n's period; keeps totals |
| Household | `prosumer<N>` | Collects readings, settles each tick (battery, then grid) |
| Load | `loadprosumer<N>` | Reads the household's load for tick n |
| Generator | `generatorprosumer<N>` | Reads the household's PV generation for tick n |
| Car | `carprosumer<N>` | Reports what the electric car takes in tick n; charges at full power from its arrival on |
| Battery | `batteryprosumer<N>` | Owns the state of charge; charges and discharges on request |

`N` is the household's id in the dataset (1–250). Which components a household has comes from the
dataset (or a manual configuration); a load is always present.

## Data flow in one tick

```mermaid
sequenceDiagram
    participant T as Tick
    participant L as Load agent
    participant Gen as Generator agent
    participant C as Car agent
    participant P as Household
    participant B as Battery
    participant G as Grid
    T->>L: tick n
    T->>Gen: tick n
    T->>C: tick n
    L->>P: load n kWh
    C->>P: car n kWh
    Gen->>P: generation n kWh
    Note over P: net = generation − load − car
    alt surplus and a battery
        P->>B: charge n kWh
        B->>P: charged n accepted soc
    else deficit and a battery
        P->>B: discharge n kWh
        B->>P: discharged n delivered soc
    end
    P->>G: grid_exchange n import export
    Note over G: bill with the household's tariff
```

- The tick is broadcast to every agent; only the load, generator and car agents use it.
- A household settles ticks **strictly in order**, with at most one battery request in flight.
  Readings for later ticks wait in a buffer, so ActressMAS's 0-or-1-turn message latency doesn't
  matter. In steady state a household settles one tick per turn.
- The world runs `ticks + 10` turns so the last ticks can finish.

## Messages

Plain strings `"action tick values…"` from `Constants/MessageTypes.cs`; every message after `tick`
carries its tick. Numbers always use the invariant culture (`Utils.Num`, `Utils.TryParseTickValues`).
Typed messages are part of the open [VPP protocol](backlog.md#vpp-protocol) decision.

| Message | From → To | Meaning |
|---|---|---|
| `tick n` | Tick → all | Start of tick n |
| `load n kWh` | Load → Household | Load in tick n |
| `car n kWh` | Car → Household | Energy the electric car takes in tick n |
| `generation n kWh` | Generator → Household | PV generation in tick n |
| `charge n kWh` | Household → Battery | Store up to this much surplus |
| `charged n accepted soc` | Battery → Household | Surplus taken in, new state of charge |
| `discharge n kWh` | Household → Battery | Deliver up to this much |
| `discharged n delivered soc` | Battery → Household | Energy delivered, new state of charge |
| `grid_exchange n import export` | Household → Grid | Settled exchange with the grid for tick n |

## Runtime and tooling

| Concern | How | Decision |
|---|---|---|
| Toolchain and tasks | mise (`mise.toml`): .NET 10 SDK, fnox, age, Python, uv | [ADR-002](adr/ADR-002-target-dotnet-10.md), [ADR-003](adr/ADR-003-mise-and-fnox.md) |
| Settings and secrets | `appsettings.json` (model), fnox (environment, secrets), Compose (container values) | [ADR-004](adr/ADR-004-settings-homes.md) |
| Containers | Docker Compose: `prosumer-dev` (`dotnet watch`, source bind-mounted, reads the database from it) `seq`, and `mlflow` | — |
| Logs | Serilog to the console (Information+) and Seq (Debug+, http://localhost:5341) | — |
| Results | Run folders in `runs/`, compared in MLflow (http://localhost:5050) | [ADR-008](adr/ADR-008-mlflow-for-results.md) |
| Docs site | `mise run docs`: Zensical serves the Markdown files locally; `tools/serve_docs.py` copies them into `.docs-site/` and keeps them in sync | — |
| Data | SQLite file built from the unchanged source workbook | [ADR-006](adr/ADR-006-gecad-dataset-and-database.md) |

## Adding an agent

1. A name builder in `Constants/AgentNames.cs` and message actions in `Constants/MessageTypes.cs`.
2. Create and add it in `World.cs`. Wrap `Act` in `try/catch`; use `Utils` for parsing and numbers.
3. Document it here (agents table, tick diagram, messages) and in the relevant feature page.
