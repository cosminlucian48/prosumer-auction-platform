# Simulation data

| Path | What | Committed |
|---|---|---|
| `source/gecad-energy-community-v1.5/` | The original dataset, unchanged (workbook + description); see its [README](source/gecad-energy-community-v1.5/README.md) | Yes |
| `build_database.py` | Builds the database from the source workbook (Python standard library only) | Yes |
| `gecad-community.db` | The SQLite database the simulation reads (`Database:Path`) | Yes, so the app runs without Python |

## Rebuilding

```bash
mise run data        # = python3 data/build_database.py
```

The script:
- verifies the workbook's MD5 checksum (Zenodo v1.5);
- checks the sheet layouts, the household and period ids, non-negative values, battery flags
  against battery models, and that there is no PV production without a PV allocation;
- writes to a temporary file and replaces the database only on success.

Rebuilding gives **identical content**. The file's bytes can differ between SQLite versions, so
use `mise run data` (the project's pinned Python) for the committed copy.

## Schema

All energy is **kWh per 15-minute period** (the source's kW × 0.25). Periods run **0–95** within the
day; tick *n* reads period *n* mod 96 (`Utils.Period`).

| Table | Columns | Content |
|---|---|---|
| `Household` | `ProsumerId` (1–250), `HasPv`, `BatteryModel` (null = none), `InitialChargeKWh` | Which household has PV and which battery (200 with PV, 150 with a battery); read by `Services/Community.cs` |
| `BatteryModel` | `Model`, `Name`, `CapacityKWh`, `MaxChargeKw`, `MaxDischargeKw`, `RoundTripEfficiency` | The 8 battery models (LG RESU family) |
| `Load` | `ProsumerId`, `Period`, `EnergyKWh` | Consumption |
| `Generation` | `ProsumerId`, `Period`, `EnergyKWh` | PV generation (0 for households without PV) |
| `Tariff` | `ProsumerId`, `Period`, `BuyEurPerKWh`, `SellEurPerKWh` | Retail tariff (two time-of-use profiles across households) and feed-in price (0.045 €/kWh) |
| `Metadata` | `Key`, `Value` | Source, citation, checksum, units |

The EV sheets of the dataset are not extracted yet; they will be when EVs are modelled.
