"""Build data/gecad-community.db from the GECAD energy community dataset (v1.5).

Run with `mise run data` (or `python3 data/build_database.py`). Uses only the Python standard
library. The source workbook is verified by checksum, every value is validated, and the database
is written to a temporary file first, so a failed run never leaves a half-built database.

Units: the source gives load and PV as kW (average power per 15-minute period) and battery
capacities labelled "kW" that are kWh. The database stores energy per period in kWh
(kWh = kW x 0.25) and battery capacity in kWh. See data/source/gecad-energy-community-v1.5/README.md.
"""

import hashlib
import os
import re
import sqlite3
import sys
import xml.etree.ElementTree as ET
import zipfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
SOURCE = HERE / "source" / "gecad-energy-community-v1.5" / "EC_EV_dataset (fixed error).xlsx"
SOURCE_MD5 = "daaf8365feaca5808369ec573004a030"
OUTPUT = HERE / "gecad-community.db"

HOUSEHOLDS = 250
PERIODS = 96
HOURS_PER_PERIOD = 0.25
NS = {"m": "http://schemas.openxmlformats.org/spreadsheetml/2006/main"}


def fail(message):
    sys.exit(f"build_database: {message}")


def verify_source():
    if not SOURCE.exists():
        fail(f"source workbook not found: {SOURCE}")
    digest = hashlib.md5(SOURCE.read_bytes()).hexdigest()
    if digest != SOURCE_MD5:
        fail(f"unexpected checksum {digest} for {SOURCE.name} (expected {SOURCE_MD5}, Zenodo v1.5)")


class Workbook:
    """Minimal .xlsx reader: cell values by sheet name and A1 reference."""

    def __init__(self, path):
        self._zip = zipfile.ZipFile(path)
        self._strings = self._shared_strings()
        self._sheet_files = self._sheet_targets()
        self._cache = {}

    def _shared_strings(self):
        if "xl/sharedStrings.xml" not in self._zip.namelist():
            return []
        root = ET.fromstring(self._zip.read("xl/sharedStrings.xml"))
        return ["".join(t.text or "" for t in si.iter(f"{{{NS['m']}}}t")) for si in root.findall("m:si", NS)]

    def _sheet_targets(self):
        rel_ns = "{http://schemas.openxmlformats.org/officeDocument/2006/relationships}id"
        rels = ET.fromstring(self._zip.read("xl/_rels/workbook.xml.rels"))
        targets = {r.get("Id"): r.get("Target").lstrip("/").replace("xl/", "") for r in rels}
        workbook = ET.fromstring(self._zip.read("xl/workbook.xml"))
        return {s.get("name"): "xl/" + targets[s.get(rel_ns)] for s in workbook.find("m:sheets", NS)}

    def sheet(self, name):
        if name not in self._cache:
            if name not in self._sheet_files:
                fail(f"sheet {name!r} not found")
            cells = {}
            root = ET.fromstring(self._zip.read(self._sheet_files[name]))
            for c in root.iter(f"{{{NS['m']}}}c"):
                v = c.find("m:v", NS)
                if v is None or v.text is None:
                    continue
                cells[c.get("r")] = self._strings[int(v.text)] if c.get("t") == "s" else v.text
            self._cache[name] = cells
        return self._cache[name]


def column(index):
    """1 -> A, 27 -> AA."""
    letters = ""
    while index:
        index, rem = divmod(index - 1, 26)
        letters = chr(65 + rem) + letters
    return letters


def number(cells, ref, what):
    value = cells.get(ref)
    try:
        return float(value)
    except (TypeError, ValueError):
        fail(f"{what}: expected a number at {ref}, found {value!r}")


def read_matrix(wb, sheet, what):
    """Sheets laid out as row 1 = household ids (B..), column A = period 1..96."""
    cells = wb.sheet(sheet)
    for h in range(1, HOUSEHOLDS + 1):
        if cells.get(f"{column(h + 1)}1") not in (str(h), f"{h}.0"):
            fail(f"{sheet}: expected household id {h} at {column(h + 1)}1")
    for p in range(1, PERIODS + 1):
        if cells.get(f"A{p + 1}") not in (str(p), f"{p}.0"):
            fail(f"{sheet}: expected period {p} at A{p + 1}")
    return {(h, p - 1): number(cells, f"{column(h + 1)}{p + 1}", what)
            for h in range(1, HOUSEHOLDS + 1) for p in range(1, PERIODS + 1)}


def read_battery_models(wb):
    """'General Information' K5:Q12: type, capacity, charge, discharge, efficiency %, name, units."""
    cells = wb.sheet("General Information")
    if cells.get("L4") != "Capacity (kW)" or cells.get("O4") != "Eficiency (%)":
        fail("General Information: battery model table not where expected (K4:Q12)")
    models = {}
    for r in range(5, 13):
        model = int(number(cells, f"K{r}", "battery model id"))
        models[model] = {
            "name": cells.get(f"P{r}"),
            "capacity_kwh": number(cells, f"L{r}", "battery capacity"),
            "max_charge_kw": number(cells, f"M{r}", "battery charge power"),
            "max_discharge_kw": number(cells, f"N{r}", "battery discharge power"),
            "round_trip_efficiency": number(cells, f"O{r}", "battery efficiency") / 100.0,
        }
    return models


def read_households(wb, models):
    """PV flags from 'General Information' (A5:C254); battery model and initial charge from 'BESS'."""
    info = wb.sheet("General Information")
    bess = wb.sheet("BESS")
    if bess.get("A2") != "Model" or bess.get("A7") != "Initial (kW)":
        fail("BESS: unexpected layout (expected Model in row 2, Initial in row 7)")
    households = []
    for h in range(1, HOUSEHOLDS + 1):
        if info.get(f"A{h + 4}") not in (str(h), f"{h}.0"):
            fail(f"General Information: expected player id {h} at A{h + 4}")
        has_pv = int(number(info, f"B{h + 4}", "PV flag")) == 1
        ess_flag = int(number(info, f"C{h + 4}", "ESS flag")) == 1
        model = int(number(bess, f"{column(h + 1)}2", "BESS model"))
        if (model != 0) != ess_flag:
            fail(f"household {h}: ESS flag {ess_flag} disagrees with BESS model {model}")
        if model and model not in models:
            fail(f"household {h}: unknown battery model {model}")
        initial = number(bess, f"{column(h + 1)}7", "BESS initial charge") if model else None
        households.append((h, int(has_pv), model or None, initial))
    return households


def build():
    verify_source()
    wb = Workbook(SOURCE)

    models = read_battery_models(wb)
    households = read_households(wb, models)
    load_kw = read_matrix(wb, "Load", "load")
    pv_kw = read_matrix(wb, "PV", "PV")
    buy = read_matrix(wb, "Buy Price", "buy price")
    sell = read_matrix(wb, "Sell Price", "sell price")

    for name, matrix in (("load", load_kw), ("PV", pv_kw), ("buy price", buy), ("sell price", sell)):
        if any(v < 0 for v in matrix.values()):
            fail(f"{name}: negative values found")
    for h, has_pv, _, _ in households:
        if not has_pv and any(pv_kw[(h, p)] for p in range(PERIODS)):
            fail(f"household {h}: PV production without a PV allocation")

    tmp = OUTPUT.with_suffix(".db.tmp")
    tmp.unlink(missing_ok=True)
    db = sqlite3.connect(tmp)
    db.executescript("""
        CREATE TABLE Metadata (Key TEXT PRIMARY KEY, Value TEXT NOT NULL);
        CREATE TABLE BatteryModel (
            Model INTEGER PRIMARY KEY, Name TEXT NOT NULL, CapacityKWh REAL NOT NULL,
            MaxChargeKw REAL NOT NULL, MaxDischargeKw REAL NOT NULL, RoundTripEfficiency REAL NOT NULL);
        CREATE TABLE Household (
            ProsumerId INTEGER PRIMARY KEY, HasPv INTEGER NOT NULL,
            BatteryModel INTEGER REFERENCES BatteryModel(Model), InitialChargeKWh REAL);
        CREATE TABLE Load (
            ProsumerId INTEGER NOT NULL, Period INTEGER NOT NULL, EnergyKWh REAL NOT NULL,
            PRIMARY KEY (ProsumerId, Period)) WITHOUT ROWID;
        CREATE TABLE Generation (
            ProsumerId INTEGER NOT NULL, Period INTEGER NOT NULL, EnergyKWh REAL NOT NULL,
            PRIMARY KEY (ProsumerId, Period)) WITHOUT ROWID;
        CREATE TABLE Tariff (
            ProsumerId INTEGER NOT NULL, Period INTEGER NOT NULL,
            BuyEurPerKWh REAL NOT NULL, SellEurPerKWh REAL NOT NULL,
            PRIMARY KEY (ProsumerId, Period)) WITHOUT ROWID;
    """)
    db.executemany("INSERT INTO Metadata VALUES (?, ?)", [
        ("source", "GECAD energy community dataset v1.5, Zenodo doi:10.5281/zenodo.11351017, CC BY 4.0"),
        ("citation", "Faia, Goncalves, Gomes, Vale (2023), Data in Brief 48, 109218, doi:10.1016/j.dib.2023.109218"),
        ("source_md5", SOURCE_MD5),
        ("period_minutes", "15"),
        ("energy_unit", "kWh per period (source kW x 0.25)"),
    ])
    db.executemany("INSERT INTO BatteryModel VALUES (?, ?, ?, ?, ?, ?)", [
        (m, v["name"], v["capacity_kwh"], v["max_charge_kw"], v["max_discharge_kw"], v["round_trip_efficiency"])
        for m, v in sorted(models.items())])
    db.executemany("INSERT INTO Household VALUES (?, ?, ?, ?)", households)
    keys = [(h, p) for h in range(1, HOUSEHOLDS + 1) for p in range(PERIODS)]
    db.executemany("INSERT INTO Load VALUES (?, ?, ?)", [(h, p, load_kw[(h, p)] * HOURS_PER_PERIOD) for h, p in keys])
    db.executemany("INSERT INTO Generation VALUES (?, ?, ?)", [(h, p, pv_kw[(h, p)] * HOURS_PER_PERIOD) for h, p in keys])
    db.executemany("INSERT INTO Tariff VALUES (?, ?, ?, ?)", [(h, p, buy[(h, p)], sell[(h, p)]) for h, p in keys])
    db.commit()
    db.execute("VACUUM")
    db.close()
    os.replace(tmp, OUTPUT)

    with_pv = sum(1 for h in households if h[1])
    with_battery = sum(1 for h in households if h[2])
    h1_load = sum(load_kw[(1, p)] for p in range(PERIODS)) * HOURS_PER_PERIOD
    print(f"wrote {OUTPUT.relative_to(HERE.parent)} ({OUTPUT.stat().st_size // 1024} KiB): "
          f"{len(households)} households ({with_pv} with PV, {with_battery} with a battery), "
          f"{PERIODS} periods, {len(models)} battery models; household 1 load {h1_load:.3f} kWh/day")


if __name__ == "__main__":
    build()
