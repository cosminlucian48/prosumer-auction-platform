# Simulation data

## What it does

Turns the published GECAD energy community dataset and OMIE's day-ahead market prices into the SQLite database the simulation reads.
Why this dataset and this approach: [ADR-006](../adr/ADR-006-gecad-dataset-and-database.md).
Provenance, versions and alternatives: [research/datasets.md](../research/datasets.md).

## Layout

| Path | What |
|---|---|
| `data/source/gecad-energy-community-v1.5/` | The published dataset, **unchanged** (workbook + description), with a README for citation and licence |
| `data/source/omie-day-ahead-2023/` | OMIE's day-ahead price files, **unchanged**, with a README on their format |
| `data/fetch_market_prices.py` | Downloaded those files; only needed for another period |
| `data/build_database.py` | Builds the database (Python standard library only) |
| `data/gecad-community.db` | The database the simulation reads (`Database:Path`); committed, so the app runs without Python |

## Building

```bash
mise run data        # = python3 data/build_database.py
```

The script:

- verifies the workbook's MD5 checksum (Zenodo v1.5);
- checks the sheet layouts, the household and period ids, non-negative values, battery flags
  against battery models, and that there is no PV production without a PV allocation;
- checks that the cars' departure and arrival periods agree with the "at home" sheet, and that every car
  can regain its trip's energy at home;
- checks that every price day has 24 hours, shifts them from Spanish to Portuguese time, and picks the
  three price days;
- writes to a temporary file and replaces the database only on success.

Rebuilding gives **identical content**. The file's bytes can differ between SQLite versions, so the
committed copy is built with `mise run data` (the project's pinned Python).

## Data model

All energy is **kWh per 15-minute period** (the source's kW × 0.25). Periods run **0–95** within the
day; tick *n* reads period *n* mod 96 (`Utils.Period`).

| Table | Columns | Content | Used by |
|---|---|---|---|
| `Household` | `ProsumerId` (1–250), `HasPv`, `BatteryModel` (null = none), `InitialChargeKWh` | PV and battery allocation (200 with PV, 150 with a battery) | `Services/Community.cs` |
| `BatteryModel` | `Model`, `Name`, `CapacityKWh`, `MaxChargeKw`, `MaxDischargeKw`, `RoundTripEfficiency` | The 8 battery models | `Services/Community.cs` |
| `Load` | `ProsumerId`, `Period`, `EnergyKWh` | Load | Load agent |
| `Generation` | `ProsumerId`, `Period`, `EnergyKWh` | PV generation (0 without PV) | Generator agent |
| `Tariff` | `ProsumerId`, `Period`, `BuyEurPerKWh`, `SellEurPerKWh` | Retail buy price (two time-of-use profiles) and feed-in price (0.045 €/kWh) | Grid agent |
| `ElectricCar` | `ProsumerId`, `DailyEnergyKWh`, `DeparturePeriod`, `ArrivalPeriod`, `ChargerKw` | The first of each household's two cars. Energy per day includes charging losses; it is away from `DeparturePeriod` up to the one before `ArrivalPeriod` | `Services/Community.cs` |
| `MarketPrice` | `Date`, `Period`, `EurPerKWh` | Day-ahead market price for Portugal, every day of January–February 2023 (hourly, repeated for the four periods of an hour) | `Services/MarketDay.cs` |
| `PriceDay` | `Name`, `Date`, `SpreadEurPerKWh` | The days with the smallest, median and largest price spread ([ADR-009](../adr/ADR-009-money-flows-and-valuation.md)) | `Services/MarketDay.cs` |
| `Metadata` | `Key`, `Value` | Source, citation, checksum, units | — |

Access is read-only through `DatabaseConnections/DatabaseConnection.cs`. The dataset's second
car, public chargers and car battery levels aren't extracted.

## Rules

- Never edit the files in `data/source/`; change the build script and rebuild instead.
- The source labels load and PV as kW (average power per period); the script stores kWh.
- The source labels battery and EV capacities "kW"; they are treated as kWh.
- A car's charger is the household's wall charger (sheet `Limits`: 7.4 or 11 kW). The sheet
  `Max EV1 Dis-Charge` mixes in public chargers around the trips, so it isn't used.
- One figure per battery model is stored as `RoundTripEfficiency`.

## Temporary

| What | Why | Replaced by |
|---|---|---|
| One day of data, repeated for multi-day runs | The dataset covers one day | A multi-day source when needed ([backlog](../backlog.md#known-limitations-and-technical-debt)) |

## Open questions

| Question | Owner |
|---|---|
| Are the dataset's battery efficiencies round-trip, and its "kW" capacities kWh? | Project owner |
