# Simulation design

The current simulation: households (**prosumers**) that consume, generate and store energy,
connected to one **grid** that supplies and buys energy and bills each household. It is built
on ActressMAS (`lib/ActressMas/`); framework behaviour is documented in
[`../actressmas/`](../actressmas/README.md).

This is the **simplified core** (December 2026). Earlier designs (AI policy, auctions, VPP,
dashboard, …) are in [`../archive/`](../archive/README.md) for review.

## At a glance

- One **tick** = one 15-minute slot of the data. A run lasts `Simulation:Days` × 96 ticks.
- Every tick, each prosumer reads its load and generation, uses its battery first, and trades
  the rest with the grid.
- The grid bills imports at the market price and pays exports at
  `market price × Simulation:FeedInPriceFactor`.
- The run stops by itself and logs a summary: energy totals per prosumer, with an
  energy-balance check, and the grid's bills and totals.
- Runs are **repeatable**: no timers, no randomness, agents run one at a time in a fixed order.

## Agents

| Agent | Name | Code | Does |
|---|---|---|---|
| Tick | `tick` | `Agents/Support/TickAgent.cs` | Broadcasts `tick n` once per turn until the last tick |
| Grid | `grid` | `Agents/Grid/GridAgent.cs` | Bills each prosumer's import/export at tick n's price; keeps totals |
| Prosumer | `prosumer<N>` | `Agents/Prosumer/ProsumerAgent.cs` | Collects readings, settles each tick (battery, then grid) |
| Load | `loadprosumer<N>` | `Agents/Prosumer/Components/ProsumerLoadAgent.cs` | Reads the household's consumption for tick n |
| Generator | `generatorprosumer<N>` | `.../ProsumerGeneratorAgent.cs` | Reads the household's generation for tick n |
| Battery | `batteryprosumer<N>` | `.../ProsumerBatteryAgent.cs` | Owns the state of charge; charges and discharges on request |

`N` is the prosumer's id in the database (1–250). The load and generator agents share
`ProsumerReadingAgent`. Which components a prosumer has comes from its `Capabilities` in the
config. A load is required; generator and battery are optional. Names are built by
`Constants/AgentNames.cs`, and agents are created by `World.cs`.

## One tick, step by step

```text
TickAgent ── tick n ──────────────► every agent (only load/generator agents use it)
LoadAgent ── load n kWh ──────────► Prosumer          (one SQLite read)
GeneratorAgent ── generation n kWh ► Prosumer          (one SQLite read)
Prosumer: net = generation − load
   net > 0 ── charge n net ───────► Battery ── charged n accepted soc ────► Prosumer
   net < 0 ── discharge n −net ───► Battery ── discharged n delivered soc ─► Prosumer
   (no battery, or net = 0: skip the battery)
Prosumer ── grid_exchange n import export ► Grid       (bills it, adds to totals)
```

- **Surplus:** `export = net − accepted`. **Deficit:** `import = −net − delivered`.
- The prosumer settles ticks **strictly in order**, with at most one battery request at a time.
  Readings for later ticks wait in a small buffer, so it doesn't matter whether a message
  arrives in the same turn or the next (ActressMAS latency is 0 or 1 turn).
- In steady state a prosumer settles one tick per turn. The world runs `ticks + 10` turns, so
  the last ticks can finish.

## Messages

Plain strings `"action tick values…"`, defined in `Constants/MessageTypes.cs`. Numbers always
use the invariant culture (`Utils.Num`, `Utils.TryParseTickValues`). Every message after `tick`
carries the tick it belongs to.

| Message | From → To | Meaning |
|---|---|---|
| `tick n` | Tick → all | Start of tick n |
| `load n kWh` | Load → Prosumer | Consumption in tick n |
| `generation n kWh` | Generator → Prosumer | Generation in tick n |
| `charge n kWh` | Prosumer → Battery | Store up to this much surplus |
| `charged n accepted soc` | Battery → Prosumer | Surplus taken in, new state of charge |
| `discharge n kWh` | Prosumer → Battery | Deliver up to this much |
| `discharged n delivered soc` | Battery → Prosumer | Energy delivered, new state of charge |
| `grid_exchange n import export` | Prosumer → Grid | Settled exchange with the grid for tick n |

## Energy and money rules

- **Units:** readings are treated as kWh per 15-minute slot, and the battery state of charge as
  kWh.
- **Battery charging:** of `accepted` kWh taken in, `accepted × ChargingEfficiency` is stored,
  limited by the free capacity.
- **Battery discharging:** delivering `X` kWh removes `X / DischargingEfficiency` from storage,
  limited by what is stored.
- **Bill:** per tick, `import × price − export × price × FeedInPriceFactor`. Positive means the
  prosumer pays. The price for tick n is the `EnergyMarketPrices` row for its time slot.
- **Energy-balance check** at the end, per prosumer:
  `generation − load = (export − import) + (into battery − out of battery)`, within 1e-6.
  It checks the bookkeeping; battery losses show up as "into" being larger than what was stored.

## Data

**Source:** the GECAD energy community dataset (250 households, one day at 15 minutes, Portugal),
Faia, Gonçalves, Gomes & Vale (2023), *Data in Brief* 48, 109218, doi:10.1016/j.dib.2023.109218;
data on Zenodo, CC BY 4.0. Provenance, versions and known problems:
[`../research/datasets.md`](../research/datasets.md).

SQLite file `myDatabase.db` (path `Database:Path`), read through
`DatabaseConnections/DatabaseConnection.cs`:

| Table | Columns | Used by |
|---|---|---|
| `ProsumerLoads` | `Time`, `ProsumerId`, `Load` | Load agent |
| `ProsumerGeneration` | `Time`, `ProsumerId`, `GenerationRate` | Generator agent |
| `EnergyMarketPrices` | `Time`, `Price` | Grid |

- `Time` is a time of day such as `"12:15:00 AM"`. The data covers **one day** (96 slots, 250
  prosumers), so day 2 repeats day 1. `Utils.SlotTime(n)` builds the key for tick n.
- A missing row is logged as a warning. A missing reading counts as 0, and a missing price
  falls back to the last known price.
- The database mostly matches `Resources/*.csv`, but has a few hand edits (for example
  prosumer 1 at midnight). Moving to the CSVs is planned.

## Configuration

Settings live where they belong. Validation and code defaults are in `Services/SimulationSettings.cs`.

| Where | What | Why there |
|---|---|---|
| `appsettings.json` | **The model**: `Simulation`, `Battery`, `Prosumers` | What is simulated; structured and versioned with the code |
| `fnox.toml` | **The environment**: `DOTNET_ENVIRONMENT`, `Seq__Url`, `Database__Path`, secrets | Where and how it runs; injected as env vars by the mise tasks |
| `docker-compose.yml` | Container values: `Seq__Url` = `http://seq:80`, `Database__Path` = `/data/…` | Defined by the Compose services and volumes themselves |
| Code defaults | Every key has one (`http://localhost:5341`, `./myDatabase.db`, …) | A plain `dotnet run` or a debugger works without fnox |
| `fnox.local.toml` | Personal overrides (git-ignored) | Only your machine |

Any key can be overridden by an environment variable (`Simulation__Days=2`).

| Key | Default | Meaning |
|---|---|---|
| `Simulation:Days` | 1 | Length of the run (× 96 ticks) |
| `Simulation:DelayAfterTurnMs` | 0 | Real-time pause per turn, only to watch a run |
| `Simulation:FeedInPriceFactor` | 0.5 | Export price = market price × factor |
| `Battery:*` | 50%, 15 kWh, 1.0, 1.0 | Default initial charge (fraction), capacity, charging and discharging efficiency |
| `Prosumers[]:Name` | — | `prosumer<N>`, N = database id; unique |
| `Prosumers[]:Capabilities` | all `true` | `HasLoad` (required), `HasGenerator`, `HasBattery` |
| `Prosumers[]:Battery` | — | Optional per-prosumer overrides of the battery defaults |
| `Seq:Url`, `Database:Path` | localhost, `./myDatabase.db` | Logging sink, data file (set in `fnox.toml` / Compose, not `appsettings.json`) |

## Running

```bash
mise run run    # on the host: runs to the end in a few seconds, prints the summary
mise run up     # Docker stack: same run, logs also in Seq at http://localhost:5341
```

Every message is logged (Serilog → console and Seq). The end summary lines start with
`Summary prosumer…`, `Grid bill …` and `Grid summary`.

## Known limitations

- **Energy units are off by 4×.** The source gives load and PV as kW (average power per 15 minutes),
  but the simulation treats each value as kWh per tick. Energy totals and bills are therefore 4×
  too high until the values are converted (kWh = kW × 0.25). See
  [`../research/datasets.md`](../research/datasets.md#problems-found).
- **The price is a retail tariff** (household 1's time-of-use tariff), not a wholesale market price,
  and the feed-in factor is an assumption; the dataset has a real feed-in price (0.045 €/kWh).
- **Blocking database reads** inside agent turns, one per reading and one per price slot. Fine
  at this size; preloading the data is the planned fix.
- **String messages.** Typed `record` messages are open decision D5.
- **Sequential only.** Parallel mode isn't used: the database singleton and the logging aren't
  designed for it.
- **No seeded randomness** yet, because nothing is random. When randomness arrives, decision D4
  covers seeding.
- Planned direction for coordination (option model per component, "options → decision" per tick):
  [`../research/energy-agents-and-eom.md`](../research/energy-agents-and-eom.md#ideas-we-adopt).
- Open decisions D3–D6 are in [`../actressmas/open-decisions.md`](../actressmas/open-decisions.md).

## Adding an agent

1. Name builder in `Constants/AgentNames.cs`, and message actions in `Constants/MessageTypes.cs`.
2. Create and add it in `World.cs`. Wrap `Act` in `try/catch`, and use `Utils` for parsing and
   numbers.
3. Document it in this file: the agents table, the tick sequence and the messages table.
