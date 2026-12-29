# /// script
# requires-python = ">=3.12"
# dependencies = ["numpy==2.4.1", "scipy==1.17.0"]
# ///
"""Central optimum for a recorded baseline run. Run: `mise run optimum` (default: the newest baseline).

Answers "what is the best any coordination could reach?": one planner controls every battery and car and
knows the whole run's load, PV, trips and market prices in advance. Nobody can do that in reality, so
this is the yardstick and not a strategy. Reads a baseline run folder and writes a run folder of the same shape, so
both can be compared file by file and in MLflow. Rules: docs/adr/ADR-009-money-flows-and-valuation.md;
how to use it: docs/features/central-optimum.md.

Households share the cable, so everything is one linear program. `--limits 300,400` prints what other
cable limits would give, for the same baseline, and writes nothing.
"""

import argparse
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
QUANTITIES = ["load_kwh", "car_kwh", "pv_generation_kwh", "battery_in_kwh", "battery_out_kwh", "battery_charge_kwh",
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
        if "overload_kwh" not in community[0]:
            fail(f"{folder.name} was recorded before the cable limit was added; record a new baseline")
        self.limit = self.description["cable_limit_kw"] * HOURS_PER_TICK  # kWh per tick
        self.overload_price = self.description["overload_eur_per_kwh"]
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


def metrics(run, ticks, limit=None):
    """The metrics of Services/RunFolder.cs, computed independently from the per-tick values."""
    start, end = run.column("battery_charge_start_kwh"), ticks["battery_charge_kwh"][:, -1]
    net = (ticks["import_kwh"] - ticks["export_kwh"]).sum(axis=0)  # community, per tick
    market_cost = float(net @ run.price)
    difference = float(((start - end) * refill_price(run)).sum())
    overload = float(np.maximum(abs(net) - (run.limit if limit is None else limit), 0).sum())
    balance = ((ticks["pv_generation_kwh"] - ticks["load_kwh"] - ticks["car_kwh"])
               - (ticks["export_kwh"] - ticks["import_kwh"])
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
        "overload_kwh": overload,
        "overload_cost_eur": overload * run.overload_price,
        "total_cost_eur": market_cost + difference + overload * run.overload_price,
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


def optimise(run, limit=None):
    """The cheapest plan for all batteries and cars together.

    Minimises  sum(price x community net) + overload price x sum(overload)
    subject to, per battery: charge[t] = charge[t-1] + in[t] x charging - out[t] / discharging, the capacity
    and power limits, and a last charge equal to the first; per car and day: the trip's energy is
    delivered while the car is at home; and for the cable: overload[t] >= |net[t]| - limit.
    """
    limit = run.limit if limit is None else limit
    n = len(run.price)
    fixed = (run.ticks["load_kwh"] - run.ticks["pv_generation_kwh"]).sum(axis=0)
    one = sp.identity(n, format="csr")
    previous = sp.diags([np.ones(n - 1)], [-1], shape=(n, n), format="csr")

    # Every device adds a block of variables: its cost, its bounds, its own equations, and how it adds to
    # the community's net energy per tick.
    cost, low, high, rows, right, to_net = [], [], [], [], [], []
    batteries, cars = [], []
    for i, h in enumerate(run.households):
        capacity = float(h["battery_capacity_kwh"])
        if capacity > 0:
            start = float(h["battery_charge_start_kwh"])
            # An empty power limit means unlimited (manual households).
            most_in, most_out = (float(h[c]) * HOURS_PER_TICK if h[c] else np.inf
                                 for c in ("battery_max_charge_kw", "battery_max_discharge_kw"))
            batteries.append((i, sum(map(len, cost))))
            cost.append(np.concatenate([np.full(2 * n, TIE_BREAK), np.zeros(n)]))
            last = np.append(np.zeros(n - 1), start)  # a battery ends as full as it started (ADR-009)
            low.append(np.concatenate([np.zeros(2 * n), last]))
            high.append(np.concatenate([np.full(n, most_in), np.full(n, most_out),
                                        np.append(np.full(n - 1, capacity), start)]))
            rows.append(sp.hstack([-float(h["battery_charging_efficiency"]) * one,
                                   one / float(h["battery_discharging_efficiency"]), one - previous]))
            right.append(np.append(start, np.zeros(n - 1)))
            to_net.append(sp.hstack([one, -one, sp.csr_matrix((n, n))]))
        if h["car_daily_kwh"]:
            period = np.arange(n) % TICKS_PER_DAY
            home = (period < int(h["car_departure_period"])) | (period >= int(h["car_arrival_period"]))
            cars.append((i, sum(map(len, cost))))
            cost.append(np.zeros(n))
            low.append(np.zeros(n))
            high.append(home * float(h["car_charger_kw"]) * HOURS_PER_TICK)
            days = n // TICKS_PER_DAY
            rows.append(sp.kron(sp.identity(days), np.ones((1, TICKS_PER_DAY))))
            right.append(np.full(days, float(h["car_daily_kwh"])))
            to_net.append(one)
    if not cost:
        fail("no battery and no car: nothing to optimise")

    device_to_net = sp.hstack(to_net, format="csr")
    # Overload is the last block. It counts in both directions, like in Services/RunFolder.cs.
    cost = np.concatenate([device_to_net.T @ run.price + np.concatenate(cost), np.full(n, run.overload_price)])
    devices = device_to_net.shape[1]
    equations = sp.hstack([sp.block_diag(rows), sp.csr_matrix((sum(map(len, right)), n))], format="csr")
    cable = sp.vstack([sp.hstack([device_to_net, -one]), sp.hstack([-device_to_net, -one])], format="csr")
    result = linprog(
        cost, A_eq=equations, b_eq=np.concatenate(right), A_ub=cable, b_ub=np.concatenate([limit - fixed, limit + fixed]),
        bounds=np.column_stack([np.concatenate([*low, np.zeros(n)]), np.concatenate([*high, np.full(n, np.inf)])]),
        method="highs")
    if result.status != 0:
        fail(f"solver: {result.message}")

    ticks = {q: run.ticks[q].copy() for q in QUANTITIES}
    # cost_eur stays the baseline's: it is the bill at the households' tariffs, which the optimum
    # doesn't use.
    for i, at in batteries:
        ticks["battery_in_kwh"][i], ticks["battery_out_kwh"][i], ticks["battery_charge_kwh"][i] = np.split(
            result.x[at:at + 3 * n], 3)
    for i, at in cars:
        ticks["car_kwh"][i] = result.x[at:at + n]
    net = (ticks["load_kwh"] + ticks["car_kwh"] - ticks["pv_generation_kwh"]
           + ticks["battery_in_kwh"] - ticks["battery_out_kwh"])
    ticks["import_kwh"], ticks["export_kwh"] = np.maximum(net, 0), np.maximum(-net, 0)
    return ticks


def compare_limits(run, limits):
    print(f"{run.description['scenario']}, overload {run.overload_price} EUR/kWh\n"
          "limit kW | baseline EUR (overload kWh) | optimum EUR (overload kWh) | optimum market cost EUR | peak kW")
    for kw in limits:
        limit = kw * HOURS_PER_TICK
        before, after = metrics(run, run.ticks, limit), metrics(run, optimise(run, limit), limit)
        print(f"{kw:8.0f} | {before['total_cost_eur']:12.2f} ({before['overload_kwh']:7.1f}) | "
              f"{after['total_cost_eur']:11.2f} ({after['overload_kwh']:6.1f}) | "
              f"{after['adjusted_market_cost_eur']:12.2f} | {after['peak_import_kw']:.0f}")


def git(*arguments):
    result = subprocess.run(["git", *arguments], cwd=ROOT, capture_output=True, text=True)
    return result.stdout.strip() if result.returncode == 0 else None


def write(run, ticks, values, baseline):
    now = datetime.now().astimezone()
    name = f"{now:%Y%m%d-%H%M%S}-optimum"
    # Several can finish in the same second; mkdir itself decides who gets a name.
    for suffix in ["", *(f"-{i}" for i in range(2, 100))]:
        folder = baseline.parent / (name + suffix)
        try:
            folder.mkdir()
            break
        except FileExistsError:
            continue
    else:
        fail(f"no free folder name for {name}")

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
    arguments = argparse.ArgumentParser()
    arguments.add_argument("baseline", nargs="?", type=Path, help="run folder (default: the newest baseline)")
    arguments.add_argument("--limits", help="only print a table for these cable limits in kW, e.g. 300,400")
    options = arguments.parse_args()

    baseline = options.baseline.resolve() if options.baseline else newest_baseline()
    run = Run(baseline)
    if run.description["mechanism"] != "baseline":
        fail(f"{baseline.name} is not a baseline run")
    check_baseline(run)
    if options.limits:
        return compare_limits(run, [float(kw) for kw in options.limits.split(",")])

    ticks = optimise(run)
    values = metrics(run, ticks)
    before, after = run.metrics["total_cost_eur"], values["total_cost_eur"]
    values["gain_eur"] = before - after
    if values["max_energy_balance_error_kwh"] > TOLERANCE:
        fail(f"implausible result: balance error {values['max_energy_balance_error_kwh']}")

    folder = write(run, ticks, values, baseline)
    print(f"optimum: {run.description['scenario']}, cable {run.description['cable_limit_kw']:.0f} kW: "
          f"total cost {before:.2f} -> {after:.2f} EUR, gain {values['gain_eur']:.2f} EUR; "
          f"overload {run.metrics['overload_kwh']:.1f} -> {values['overload_kwh']:.1f} kWh; "
          f"peak import {run.metrics['peak_import_kw']:.0f} -> {values['peak_import_kw']:.0f} kW\noptimum: {folder}")


if __name__ == "__main__":
    main()
