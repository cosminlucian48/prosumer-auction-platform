# GECAD energy community dataset, v1.5 (original files)

These files are the published dataset, **unchanged**. Do not edit them; the database is derived
from them by `../../build_database.py`.

| | |
|---|---|
| Title | A complete energy community dataset with photovoltaic generation, battery energy storage systems and electric vehicles (v1.5) |
| Authors | Ricardo Faia, Calvin Gonçalves, Luis Gomes, Zita Vale (GECAD, Polytechnic of Porto) |
| Published | Zenodo, 27 May 2024, [doi:10.5281/zenodo.11351017](https://doi.org/10.5281/zenodo.11351017) |
| Licence | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/): attribution required |
| **Cite** (as the authors ask) | Faia, R., Gonçalves, C., Gomes, L., Vale, Z. (2023). *Dataset of an energy community with prosumer consumption, photovoltaic generation, battery storage, and electric vehicles.* Data in Brief 48, 109218. [doi:10.1016/j.dib.2023.109218](https://doi.org/10.1016/j.dib.2023.109218) |

| File | MD5 |
|---|---|
| `EC_EV_dataset (fixed error).xlsx` | `daaf8365feaca5808369ec573004a030` (matches Zenodo) |
| `General description.docx` | Describes every sheet |

**Version 1.5 vs 1.0:** only the premium-EV rows of the `EVs` sheet changed (capacity,
charge/discharge power, initial/final level). Load, PV, prices and batteries are identical. See
[`docs/research/datasets.md`](../../../docs/research/datasets.md).

**Units in the source** (handled by the build script):
- `Load` and `PV` are labelled **kW**, the average power per 15-minute period. The database stores
  kWh (× 0.25).
- Battery and EV capacities are labelled "kW" but are **kWh**.
- Battery efficiency is one figure per model, stored as a **round-trip** efficiency. This is an
  assumption, not yet verified against the paper or the manufacturer's data sheets.
