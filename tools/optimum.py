# /// script
# requires-python = ">=3.12"
# dependencies = ["numpy==2.4.1", "scipy==1.17.0"]
# ///
"""Central optimum for a recorded baseline run. Run: `mise run optimum` (default: the newest baseline).

Answers "what is the most any coordination could gain?": one planner controls every battery and knows
the whole run's load, PV and market prices in advance. No real VPP can do that, so this is an upper
bound and not a strategy. Reads a baseline run folder and writes a run folder of the same shape, so
both can be compared file by file and in MLflow. Rules: docs/adr/ADR-009-money-flows-and-valuation.md;
how to use it: docs/features/central-optimum.md.

Without a limit that households share (a transformer), their batteries don't affect each other, so the
community's optimum is the sum of one small linear program per battery.
"""

import csv
import json
import subprocess
import sys
from datetime import datetime
from pathlib import Path

import numpy as np
import scipy.sparse as sp
from scipy.optimize import linprog

ROOT = Path(__file__).resolve().parent.parent
RUNS = ROOT / "runs"
HOURS_PER_TICK = 0.25
TICKS_PER_DAY = 96
TOLERANCE = 1e-6  # kWh or EUR; rounding in the solver and in the sums

# EUR per kWh moved through a battery. Not a real cost: it only breaks ties, so the solver doesn't cycle
# a battery when that gains nothing. Far too small to change a result in cents.
TIE_BREAK = 1e-7

# The quantities per household and tick, in the order of the CSV columns.
QUANTITIES = ["load_kwh", "pv_generation_kwh", "battery_in_kwh", "battery_out_kwh", "battery_charge_kwh",
              "import_kwh", "export_kwh", "cost_eur"]


def fail(message):
    sys.exit(f"optimum: {message}")


def newest_baseline():
    for file in sorted(RUNS.glob("*/run.json"), reverse=True):
        if json.loads(file.read_text(encoding="utf-8"))["mechanism"] == "baseline":
            return file.parent
    fail("no baseline in runs/; create one with `mise run experiment`")


def read_csv(file):
    with open(file, encoding="utf-8", newline="") as f:
        return list(csv.DictReader(f))


class Run:
    """A run folder in memory: `ticks[quantity]` is a households x ticks array."""

    def __init__(self, folder):
        self.description = json.loads((folder / "run.json").read_text(encoding="utf-8"))
        if self.description["complete_ticks"] != self.description["ticks"]:
            fail(f"{folder.name} has incomplete ticks")
        self.households = read_csv(folder / "households.csv")
        community = read_csv(folder / "community_ticks.csv")
        if "market_price_eur_per_kwh" not in community[0]:
            fail(f"{folder.name} has no market prices (recorded before they were added); record a new baseline")
        self.times = [row["time"] for row in community]
        self.price = np.array([float(row["market_price_eur_per_kwh"]) for row in community])

        index = {h["household"]: i for i, h in enumerate(self.households)}
        self.ticks = {q: np.zeros((len(index), len(community))) for q in QUANTITIES}
        for row in read_csv(folder / "household_ticks.csv"):
            for q in QUANTITIES:
                self.ticks[q][index[row["household"]], int(row["tick"])] = float(row[q])

        self.metrics = json.loads((folder / "metrics.json").read_text(encoding="utf-8"))

    def column(self, name):
        return np.array([float(h[name]) for h in self.households])


def metrics(run, ticks):
    """The metrics of Services/RunFolder.cs, computed independently from the per-tick values."""
    start, end = run.column("battery_charge_start_kwh"), ticks["battery_charge_kwh"][:, -1]
    net = (ticks["import_kwh"] - ticks["export_kwh"]).sum(axis=0)  # community, per tick
    market_cost = float(net @ run.price)
    difference = float(((start - end) * refill_price(run)).sum())
    balance = ((ticks["pv_generation_kwh"] - ticks["load_kwh"]) - (ticks["export_kwh"] - ticks["import_kwh"])
               - (ticks["battery_in_kwh"] - ticks["battery_out_kwh"])).sum(axis=1)
    result = {q: float(ticks[q].sum()) for q in QUANTITIES if q not in ("battery_charge_kwh", "cost_eur")}
    result |= {
        "battery_charge_start_kwh": float(start.sum()),
        "battery_charge_end_kwh": float(end.sum()),
        "billed_eur": float(ticks["cost_eur"].sum()),
        "max_energy_balance_error_kwh": float(abs(balance).max()),
        "market_cost_eur": market_cost,
        "battery_difference_eur": difference,
        "adjusted_market_cost_eur": market_cost + difference,
    }
    for direction, flow in (("import", net), ("export", -net)):
        tick = int(flow.argmax())
        result[f"peak_{direction}_kw"] = max(0.0, float(flow[tick]) / HOURS_PER_TICK)
        if flow[tick] > 0:
            result[f"peak_{direction}_time"] = f"day {tick // TICKS_PER_DAY + 1} {run.times[tick]}"
    return result


def refill_price(run):
    """What one stored kWh is worth, per household: putting it back at the cheapest price, with charging losses."""
    return run.price.min() / run.column("battery_charging_efficiency")


def check_baseline(run):
    """The recorded metrics must follow from the recorded ticks; otherwise the comparison is meaningless."""
    for name, value in metrics(run, run.ticks).items():
        recorded = run.metrics[name]
        same = value == recorded if isinstance(value, str) else abs(value - recorded) < TOLERANCE
        if not same:
            fail(f"baseline metric {name}: recorded {recorded}, recomputed {value}")


def schedule(price, refill, start, capacity, charging, discharging, max_in, max_out):
    """The cheapest schedule of one battery: energy in, energy out and stored energy per tick (kWh).

    Minimises  sum(price x (in - out)) - refill x charge at the end
    subject to charge[t] = charge[t-1] + in[t] x charging - out[t] / discharging,  0 <= charge <= capacity
    and the power limits. Load and PV don't appear: buying and selling have the same market price, so
    they add a constant to the cost whatever the battery does.
    """
    n = len(price)
    one = sp.identity(n, format="csr")
    previous = sp.diags([np.ones(n - 1)], [-1], shape=(n, n), format="csr")
    equations = sp.hstack([-charging * one, one / discharging, one - previous], format="csr")
    at_start = np.zeros(n)
    at_start[0] = start
    value_at_end = np.zeros(n)
    value_at_end[-1] = -refill

    result = linprog(
        np.concatenate([price + TIE_BREAK, -price + TIE_BREAK, value_at_end]),
        A_eq=equations, b_eq=at_start, method="highs",
        bounds=[(0, max_in)] * n + [(0, max_out)] * n + [(0, capacity)] * n)
    if result.status != 0:
        fail(f"solver: {result.message}")
    return np.split(result.x, 3)


def optimise(run):
    ticks = {q: run.ticks[q].copy() for q in QUANTITIES}
    # cost_eur stays the baseline's: households never pay more than that bill, and how the VPP's gain
    # is shared isn't decided yet (ADR-009).
    refill = refill_price(run)
    for i, h in enumerate(run.households):
        capacity = float(h["battery_capacity_kwh"])
        if capacity == 0:
            continue
        # An empty power limit means unlimited (manual households).
        limits = [float(h[c]) * HOURS_PER_TICK if h[c] else None
                  for c in ("battery_max_charge_kw", "battery_max_discharge_kw")]
        taken, delivered, charge = schedule(
            run.price, refill[i], float(h["battery_charge_start_kwh"]), capacity,
            float(h["battery_charging_efficiency"]), float(h["battery_discharging_efficiency"]), *limits)
        net = ticks["load_kwh"][i] - ticks["pv_generation_kwh"][i] + taken - delivered
        ticks["battery_in_kwh"][i], ticks["battery_out_kwh"][i], ticks["battery_charge_kwh"][i] = taken, delivered, charge
        ticks["import_kwh"][i], ticks["export_kwh"][i] = np.maximum(net, 0), np.maximum(-net, 0)
    return ticks


def git(*arguments):
    result = subprocess.run(["git", *arguments], cwd=ROOT, capture_output=True, text=True)
    return result.stdout.strip() if result.returncode == 0 else None


def write(run, ticks, values, baseline):
    now = datetime.now().astimezone()
    folder = baseline.parent / f"{now:%Y%m%d-%H%M%S}-optimum"
    folder.mkdir()

    def write_csv(name, header, rows):
        with open(folder / name, "w", encoding="utf-8", newline="") as f:
            csv.writer(f, lineterminator="\n").writerows([header, *rows])

    sums = {q: ticks[q].sum(axis=0) for q in QUANTITIES}
    net = sums["import_kwh"] - sums["export_kwh"]
    write_csv("community_ticks.csv", ["tick", "time", *QUANTITIES, "market_price_eur_per_kwh", "market_cost_eur"], (
        [t, time, *(float(sums[q][t]) for q in QUANTITIES), float(run.price[t]), float(net[t] * run.price[t])]
        for t, time in enumerate(run.times)))
    write_csv("household_ticks.csv", ["household", "tick", "time", *QUANTITIES], (
        [h["household"], t, time, *(float(ticks[q][i, t]) for q in QUANTITIES)]
        for i, h in enumerate(run.households) for t, time in enumerate(run.times)))

    households = []
    for i, h in enumerate(run.households):
        totals = {q: float(ticks[q][i].sum()) for q in QUANTITIES if q not in ("battery_charge_kwh", "cost_eur")}
        households.append({**h, **totals, "battery_charge_end_kwh": float(ticks["battery_charge_kwh"][i, -1])})
    write_csv("households.csv", list(households[0]), (h.values() for h in households))

    (folder / "metrics.json").write_text(json.dumps(values, indent=2) + "\n", encoding="utf-8")
    changes = git("status", "--porcelain", "--", ".", ":!docs", ":!*.md")
    description = {
        **run.description, "folder": folder.name, "name": "optimum", "mechanism": "optimum",
        "started_at": now.isoformat(), "based_on": baseline.name,
        "git_commit": git("rev-parse", "HEAD") or "unknown",
        "uncommitted_changes": None if changes is None else bool(changes),
    }
    # Last on purpose: a folder without run.json is an unfinished write.
    (folder / "run.json").write_text(json.dumps(description, indent=2) + "\n", encoding="utf-8")
    return folder


def main():
    baseline = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else newest_baseline()
    run = Run(baseline)
    if run.description["mechanism"] != "baseline":
        fail(f"{baseline.name} is not a baseline run")
    check_baseline(run)

    ticks = optimise(run)
    values = metrics(run, ticks)
    before, after = run.metrics["adjusted_market_cost_eur"], values["adjusted_market_cost_eur"]
    values["gain_eur"] = before - after

    # The baseline's schedule is one the planner could have chosen, so it can't be better.
    if values["gain_eur"] < -TOLERANCE or values["max_energy_balance_error_kwh"] > TOLERANCE:
        fail(f"implausible result: gain {values['gain_eur']}, balance error {values['max_energy_balance_error_kwh']}")

    folder = write(run, ticks, values, baseline)
    print(f"optimum: {run.description['scenario']}: adjusted market cost {before:.2f} -> {after:.2f} EUR, "
          f"gain {values['gain_eur']:.2f} EUR; peak import {run.metrics['peak_import_kw']:.0f} -> "
          f"{values['peak_import_kw']:.0f} kW\noptimum: {folder}")


if __name__ == "__main__":
    main()
