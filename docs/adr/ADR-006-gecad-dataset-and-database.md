# ADR-006: GECAD v1.5 as the dataset, SQLite built from the unchanged source

Status: Accepted
Date: 2026-12-17
Author: Claude (drafted)
Deciders: project owner

## Context

- The simulation read a hand-made 18 MB SQLite file and CSV extracts, with no source information,
  a few hand edits, padded CSVs, and a unit error: load and PV are kW per 15 minutes but were read as
  kWh, so all energy and bills were 4× too high.
- The data comes from the GECAD energy community dataset (Zenodo, CC BY 4.0). Version 1.5 fixes
  the premium-EV specs; everything else is identical to v1.0.
- Other datasets were reviewed (RWTH Aachen optimised prosumers, Ausgrid Solar Home, Forest
  sur-Marque, Pecan Street): see [research/datasets.md](../research/datasets.md).

## Decision

- **GECAD v1.5 is the primary dataset.** The published workbook is stored unchanged and
  checksum-verified in `data/source/gecad-energy-community-v1.5/`.
- **`data/build_database.py`** (Python standard library, `mise run data`) builds
  `data/gecad-community.db`: energy in kWh per period, periods 0–95, households with their PV and
  battery allocation, battery models, and each household's tariff. The database is committed, so the
  app runs without Python.
- **SQLite stays** as the storage format for now.
- Later additions (a wholesale price from OMIE, multi-day data) are backlog items.

Details: [features/simulation-data.md](../features/simulation-data.md).

## Alternatives considered

- **Read the CSVs directly:** simpler to inspect, but they were derived, padded and unversioned.
- **RWTH Aachen dataset:** a full year, but only about six distinct load profiles (near-identical
  households) and a non-commercial licence.
- **Ausgrid Solar Home:** measured, multi-year, but no batteries or prices; a candidate for
  multi-day runs later.

## Consequences

- ✅ Reproducible, checked data with correct units; 1.4 MB instead of 18 MB.
- ✅ Real tariffs, feed-in price and battery models for all 250 households.
- ❌ One day only; day 2 repeats day 1.
- ❌ Two assumptions: battery efficiency is treated as round-trip, and source "kW" capacities as kWh.
- ❌ Database file bytes depend on the SQLite version (content is identical).
