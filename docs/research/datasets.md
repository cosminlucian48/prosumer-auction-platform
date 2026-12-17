# Datasets

Research notes (December 2026): where the simulation's data comes from, problems found in how we
use it, and candidate alternatives. The current data pipeline is described in
[`../simulation/README.md`](../simulation/README.md#data).

## 1. Current dataset: GECAD energy community

**Citation** (the authors ask that the paper be cited):
Faia, R., Gonçalves, C., Gomes, L., Vale, Z. (2023). *Dataset of an energy community with prosumer
consumption, photovoltaic generation, battery storage, and electric vehicles.* Data in Brief 48,
109218. doi:10.1016/j.dib.2023.109218 (PMC10293983).

**Data:** Zenodo, *A complete energy community dataset with photovoltaic generation, battery
energy storage systems and electric vehicles*. Licence **CC BY 4.0**.

| Version | Date | DOI | File |
|---|---|---|---|
| 1.0 | 2023-02-03 | [10.5281/zenodo.7602546](https://zenodo.org/record/7602546) | `EC_EV_dataset.xlsx` |
| **1.5** | 2024-05-27 | [10.5281/zenodo.11351017](https://zenodo.org/records/11351017) | `EC_EV_dataset (fixed error).xlsx` (MD5 `daaf8365feaca5808369ec573004a030`) |

Authors: GECAD research group, Polytechnic of Porto (ISEP), Portugal.

### What it contains

- 250 residential households, **15-minute data for one day** (96 periods).
- About 200 households with PV and 150 with a battery; **2 EVs per household** (500 in total).
- Synthetic community built from real smart-meter profiles: consumption from London (UK Power
  Networks) and Sceaux, France; PV from IEEE PES-ISS data.
- 19 sheets, including: `Load`, `PV`, `BESS` (battery specs per model), `Buy Price` (EDP retail
  time-of-use tariff, 2 profiles across households, 0.1073–0.2336 €/kWh), `Sell Price` (feed-in,
  a fixed **0.045 €/kWh**, Portugal 2023), EV specs, trips and charging, and public chargers in
  Porto and Vila Nova de Gaia.
- `General description.docx` explains every sheet.

### Version 1.5 vs 1.0

A cell-by-cell comparison of all 19 sheets found changes **only in the `EVs` sheet**, in 5 rows of
the premium-EV (EV2) section, for 246 households:

| Row | Meaning | v1.0 → v1.5 (household 1) |
|---|---|---|
| 29 | Battery capacity | 113 → 66.5 |
| 30–31 | Charge / discharge power | 48.8 → 101.6 |
| 33–34 | Initial / final battery level (20% of capacity) | 22.6 → 13.3 |

The release notes mention only rows 29–31; rows 33–34 follow from them. Load, PV, prices and
battery data are **identical**, so the simulation's data is unaffected. Use v1.5 once EVs are
modelled.

### How the project uses it

- **Since December 2026:** the v1.5 workbook is stored unchanged in
  `data/source/gecad-energy-community-v1.5/`, and `data/build_database.py` builds
  `data/gecad-community.db` from it (energy in kWh, periods 0–95, households, battery models,
  tariffs); see [`data/README.md`](../../data/README.md).
- **Before that:** `Resources/*.csv` and `myDatabase.db` were extracted by hand (April 2024) from
  the `Load` and `PV` sheets and from household 1's `Buy Price` column, with no source information.
  Provenance was traced through the workbook's metadata and by matching values. Those files were
  removed.

### Problems found

Status as of 2026-12-17: 1, 3, 4 and 5 are fixed; 2 (no wholesale price) and 6 (one day) remain.

1. **Units (important).** The source labels `Load` and `PV` as **kW**: average power per
   15-minute period. The simulation treats each value as **kWh per tick**.
   - Energy per tick = kW × 0.25 h, so **all energy totals and bills are 4× too high**.
   - Household 1's day is about 23 kWh, not the ~93–109 kWh the simulation reports.
   - The source also labels battery capacities "kW" where kWh is meant.
2. **The "market price" is a retail tariff.** `EnergyMarketPrices` is household 1's EDP
   time-of-use tariff, not a wholesale market price. Only one of the two tariff profiles is used.
3. **The feed-in price exists in the data** (0.045 €/kWh). Our `FeedInPriceFactor` (0.5 × price)
   is an invented assumption.
4. **Battery and PV allocation are ignored.** The dataset assigns batteries (with specs) to
   about 150 households and PV to about 200. Our config invents a 20 kWh battery for prosumer 1.
5. **Data hygiene:**
   - `ProsumerLoads.csv` has 1,048,576 lines; everything after the 24,000 real rows is empty
     `,,` padding up to Excel's row limit.
   - `myDatabase.db` is 18 MB, of which about 93% is free space.
   - The database has a few hand edits that differ from the source (e.g. prosumer 1 at midnight:
     load 3.0 vs 1.557, generation 1 vs 0).
6. **One day only.** Multi-day runs repeat the same 96 periods.

## 2. Reviewed: RWTH Aachen optimised prosumer profiles

**Citation:** van Ouwerkerk, J., Celi Cortés, M., Nsir, N., Gong, J., Figgener, J., Zurmühlen, S.,
Bußar, C., Sauer, D. U. *Optimized load profiles of German residential prosumers for 2020, 2021,
2022, 2023, and 2030.* Dataset, ISEA RWTH Aachen University. Licence **CC BY-NC 4.0**.
Companion paper: *Quantifying benefits of renewable investments for German residential prosumers
in times of volatile energy markets*, Nature Communications (2024), doi:10.1038/s41467-024-51967-6.

**Built from:** HTW Berlin load profiles (CC BY-NC 4.0), Fraunhofer ISE synPRO heat profiles,
EPEX SPOT day-ahead prices via Energy-Charts, renewables.ninja irradiance and DWD temperature.

**Structure** (8.3 GB, about 1,650 files): every scenario folder holds **one cost-optimised
household for one year**, at 15-minute resolution (35,040 rows, energy in **kWh**), as `.xlsx`,
`.pkl`, a compact summary and the solver model (`model.lp`).

| Dimension | Values |
|---|---|
| Year | 2020, 2021, 2022, 2023, 2030 |
| Equipment | H0 gas only · H1 PV (8.7 kWp) · H2 PV + battery (9.4 kWh) · H3 PV + heat pump · H4 PV + battery + heat pump |
| Residents | E1–E6 (2,350 – 8,100 kWh/yr) |
| Building age | TH1–TH5 (heating demand) |
| Variants | EV charging, larger PV, fixed vs dynamic prices (`elec_price`), price breaks, interest rates |

**Findings:**
- Electricity demand depends **only on the number of residents** and is identical across years
  and equipment: about **6 distinct load profiles** in total.
- There is **one PV profile** (one site, one weather year, ≈1,109 kWh per kWp).
- The years differ in prices and costs only.
- All energy flows are **optimiser output** (cost-minimal, perfect foresight), not measured
  behaviour.

**Verdict:** not a replacement for GECAD. 250 households would be near-identical clones. It is
valuable for:
- a year of realistic **dynamic prices** and PV seasonality;
- realistic **sizing** (battery capacity and inverter power, PV, heat pumps);
- the **optimal dispatch as a benchmark**, a "central optimum" per archetype to compare agent
  outcomes against.

**Practical:** never load the `.pkl` files (unpickling downloaded files can run arbitrary code);
the same data is in the `.xlsx` files. The raw download was deleted from the repo folder because
of its size.

## 3. Other candidates

Not downloaded. Details come from the publishers' pages (December 2026) unless marked otherwise.

| Dataset | Content | Size and period | Licence | Notes |
|---|---|---|---|---|
| **Ausgrid Solar Home Electricity** (Sydney) | Measured consumption + gross PV generation | 300 solar homes, ~3 years, 30 min | CC BY | Best for multi-day realism with distinct households; no batteries or prices |
| **HTW Berlin** load profiles | Real household electricity profiles | About 74 households, 1 s resolution, 1 year (from memory, **verify**) | CC BY-NC 4.0 (per the RWTH licence file) | The source of the RWTH loads; diverse households |
| **Forest sur-Marque** community (Zenodo [10632004](https://zenodo.org/records/10632004)) | 24 homes, 3 kWp PV each, 4 battery models, 5-point EV parking, EDF tariffs and feed-in, **MV/LV network and cable data** | 1 day, 15 min | CC BY 4.0 | Small, but includes grid topology, useful for network constraints |
| **Pecan Street Dataport** (Austin, US) | Very rich: 1 min/15 min, solar, EVs, appliances | Hundreds of homes, years | Free academic tier, **no redistribution** | Cannot be committed or shared |
| **WPuQ** (Lower Saxony) | Household + heat-pump loads, PV via self-consumption | 38 homes, 2018–2020 | Check record | For heat-pump / flexibility studies |
| **HEAPO** (Zurich) | Smart-meter load of heat-pump homes | 1,408 homes, 15 min | CC BY 4.0 | No PV or batteries |
| **OMIE** / **ENTSO-E Transparency** | Day-ahead market prices (Iberia / all European zones) | Many years | Public | For real market prices |

## 4. Recommendations

1. **Now:** keep GECAD.
   - Convert kW → kWh (× 0.25) when reading.
   - Add the dataset citation to the simulation docs.
   - Store the raw source (v1.5 workbook + description) in one place, e.g.
     `data/source/gecad-energy-community-v1.5/`, with a README covering citation, version,
     licence, checksum, units and what is extracted.
   - Drop the v1.0 duplicate and the padded rows.
2. **Next, with GECAD's own data:**
   - real feed-in price (0.045 €/kWh);
   - both tariff profiles;
   - the dataset's battery and PV allocation and specs.
3. **For multi-day experiments:** load and PV from **Ausgrid** (or HTW Berlin for European
   households), battery specs from GECAD, prices from **OMIE / ENTSO-E** or the RWTH dynamic price
   series. State the mixing of sources as a modelling assumption.
4. **For benchmarking:** RWTH optimal dispatch as a per-archetype central optimum.
5. **For grid constraints, later:** the Forest sur-Marque network data.
