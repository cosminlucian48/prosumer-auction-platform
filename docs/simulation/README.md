# Simulation design

The current simulation: households (**prosumers**) that consume, generate and store energy,
connected to one **grid** that supplies and buys energy and bills each household. It is built
on ActressMAS (`lib/ActressMas/`); framework behaviour is documented in
[`../actressmas/`](../actressmas/README.md).

This is the **simplified core** (December 2026). Earlier designs (AI policy, auctions, VPP,
dashboard, …) are in [`../archive/`](../archive/README.md) for review.

## At a glance

- One **tick** = one 15-minute slot of the data. A run lasts `Simulation:Days` × 96 ticks.
- By default the community is **all 250 households of the dataset**, each with its real PV and
  battery (or none); `Simulation:HouseholdIds` picks a subset.
- Every tick, each prosumer reads its load and generation, uses its battery first, and trades
  the rest with the grid.
- The grid bills each household with its own tariff from the dataset: imports at its retail buy
  price, exports at the feed-in price (0.045 €/kWh).
- The run stops by itself and logs a summary: energy totals per prosumer, with an
  energy-balance check, and the grid's bills and totals.
- Runs are **repeatable**: no timers, no randomness, agents run one at a time in a fixed order.

## Agents

| Agent | Name | Code | Does |
|---|---|---|---|
| Tick | `tick` | `Agents/Support/TickAgent.cs` | Broadcasts `tick n` once per turn until the last tick |
| Grid | `grid` | `Agents/Grid/GridAgent.cs` | Bills each prosumer's import/export with its tariff for tick n's period; keeps totals |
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

- **Units:** readings are kWh per 15-minute period (the database already converted the source's kW),
  and the battery state of charge is kWh.
- **Battery charging:** of `accepted` kWh taken in, `accepted × ChargingEfficiency` is stored,
  limited by the free capacity and by `MaxChargeKw × 0.25 h` per tick.
- **Battery discharging:** delivering `X` kWh removes `X / DischargingEfficiency` from storage,
  limited by what is stored and by `MaxDischargeKw × 0.25 h` per tick.
- **Dataset batteries:** capacity, power limits and initial charge come from the dataset's battery
  model. Its single efficiency figure is treated as **round-trip** and split evenly
  (charging = discharging = √η), an assumption noted in [`data/README.md`](../../data/README.md).
- **Bill:** per tick, `import × buy price − export × feed-in price`, using the prosumer's own
  tariff for the tick's period (table `Tariff`). Positive means the prosumer pays.
- **Energy-balance check** at the end, per prosumer:
  `generation − load = (export − import) + (into battery − out of battery)`, within 1e-6.
  It checks the bookkeeping; battery losses show up as "into" being larger than what was stored.

## Data

**Source:** the GECAD energy community dataset (250 households, one day at 15 minutes, Portugal),
Faia, Gonçalves, Gomes & Vale (2023), *Data in Brief* 48, 109218, doi:10.1016/j.dib.2023.109218;
data on Zenodo, CC BY 4.0. Provenance, versions and known problems:
[`../research/datasets.md`](../research/datasets.md).

SQLite file `data/gecad-community.db` (path `Database:Path`), built from the original workbook by
`data/build_database.py` (`mise run data`) and read through
`DatabaseConnections/DatabaseConnection.cs`. Full schema: [`data/README.md`](../../data/README.md).

| Table | Used by |
|---|---|
| `Load` (kWh per period) | Load agent |
| `Generation` (kWh per period) | Generator agent |
| `Tariff` (buy and feed-in €/kWh per household and period) | Grid |
| `Household`, `BatteryModel` | `Services/Community.cs`: which households have PV and which battery |

- Periods run 0–95. The data covers **one day**, so tick *n* reads period *n* mod 96
  (`Utils.Period`) and day 2 repeats day 1.
- A missing row is logged as a warning. A missing reading counts as 0, and a missing tariff as a
  price of 0.

## Configuration

Settings live where they belong. Validation and code defaults are in `Services/SimulationSettings.cs`.

| Where | What | Why there |
|---|---|---|
| `appsettings.json` | **The model**: `Simulation` (incl. `HouseholdIds`), `Battery`, `Prosumers` | What is simulated; structured and versioned with the code |
| `fnox.toml` | **The environment**: `DOTNET_ENVIRONMENT`, `Seq__Url`, `Database__Path`, secrets | Where and how it runs; injected as env vars by the mise tasks |
| `docker-compose.yml` | Container values: `Seq__Url` = `http://seq:80`, `Database__Path` = `/data/…` | Defined by the Compose services and volumes themselves |
| Code defaults | Every key has one (`http://localhost:5341`, `./data/gecad-community.db`, …) | A plain `dotnet run` or a debugger works without fnox |
| `fnox.local.toml` | Personal overrides (git-ignored) | Only your machine |

Any key can be overridden by an environment variable (`Simulation__Days=2`).

| Key | Default | Meaning |
|---|---|---|
| `Simulation:Days` | 1 | Length of the run (× 96 ticks) |
| `Simulation:DelayAfterTurnMs` | 0 | Real-time pause per turn, only to watch a run |
| `Simulation:HouseholdIds` | `[]` = all 250 | Dataset households to simulate, with their real PV and battery |
| `Prosumers[]` | `[]` | **Manual households** instead of the dataset, for hand-made test cases; can't be combined with `HouseholdIds` |
| `Prosumers[]:Name` | — | `prosumer<N>`, N = database id (load and PV data); unique |
| `Prosumers[]:Capabilities` | all `true` | `HasLoad` (required), `HasGenerator`, `HasBattery` |
| `Prosumers[]:Battery` | — | Per-prosumer overrides of the `Battery` defaults |
| `Battery:*` (manual households only) | 50%, 15 kWh, 1.0, 1.0, no limit | Initial charge (fraction), capacity, charging / discharging efficiency, `MaxChargeKw` / `MaxDischargeKw` |
| `Seq:Url`, `Database:Path` | localhost, `./data/gecad-community.db` | Logging sink, data file (set in `fnox.toml` / Compose, not `appsettings.json`) |

## Running

```bash
mise run run    # on the host: runs to the end in a few seconds, prints the summary
mise run up     # Docker stack: same run, logs also in Seq at http://localhost:5341
```

The console shows Information and above: the run settings and the end summary (`Community:`,
`Energy balance …`, `Grid summary:`). Seq also receives Debug: every message, plus per-household
`Summary prosumer…` and `Grid bill …` lines.

**Baseline check:** `mise run reference` runs `tools/reference_model.py`, an independent plain-loop
implementation of the same rules. With all dataset households, its totals and total bill must equal
the simulation's `Community:` / `Grid summary:` lines. Current baseline (1 day, 250 households):
import 3,398.087 kWh, export 341.492 kWh, total billed 596.1811 €.

## Known limitations

- **There is no wholesale market price yet;** the VPP's market price is a later step (see
  [`../thesis-direction.md`](../thesis-direction.md#8-data)).
- **Blocking database reads** inside agent turns, one per reading and one per settled tick. Fine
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
