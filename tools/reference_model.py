"""Independent reference model of the baseline simulation.

The same rules as the agent simulation (battery first, then grid; power limits; round-trip
efficiency split evenly; each household's tariff), as a plain loop without agents or messages.
The agent simulation with all dataset households must print the same community totals and the
same total bill. Use it to prove that refactorings (e.g. the option model) don't change the baseline.

Run: `mise run reference` (or `python3 tools/reference_model.py data/gecad-community.db`)
and compare with the `Community:` and `Grid summary:` lines of `mise run run`.
"""
import math
import sqlite3
import sys

db = sqlite3.connect(sys.argv[1])
households = db.execute("""SELECT h.ProsumerId, h.HasPv, h.BatteryModel, h.InitialChargeKWh,
    b.CapacityKWh, b.MaxChargeKw, b.MaxDischargeKw, b.RoundTripEfficiency
    FROM Household h LEFT JOIN BatteryModel b ON b.Model = h.BatteryModel ORDER BY h.ProsumerId""").fetchall()
load = {(p, t): e for p, t, e in db.execute("SELECT ProsumerId, Period, EnergyKWh FROM Load")}
gen = {(p, t): e for p, t, e in db.execute("SELECT ProsumerId, Period, EnergyKWh FROM Generation")}
tariff = {(p, t): (b, s) for p, t, b, s in db.execute("SELECT ProsumerId, Period, BuyEurPerKWh, SellEurPerKWh FROM Tariff")}

T = {"load": 0, "gen": 0, "bin": 0, "bout": 0, "imp": 0, "exp": 0, "bill": 0}
for pid, has_pv, model, init, cap, max_c, max_d, rt in households:
    eta = math.sqrt(rt) if model else 1
    soc = init if model else 0
    for t in range(96):
        l = load[(pid, t)]
        g = gen[(pid, t)] if has_pv else 0
        net = g - l
        b_in = b_out = 0
        if model and abs(net) > 1e-9:
            if net > 0:
                inp = min(net, max_c * 0.25)
                stored = min(cap - soc, inp * eta)
                soc += stored
                b_in = stored / eta
            else:
                delivered = min(min(-net, max_d * 0.25), soc * eta)
                soc = max(0, soc - delivered / eta)
                b_out = delivered
        imp = max(0, -net - b_out) if net < 0 else 0
        exp = max(0, net - b_in) if net > 0 else 0
        buy, sell = tariff[(pid, t)]
        T["load"] += l; T["gen"] += g; T["bin"] += b_in; T["bout"] += b_out
        T["imp"] += imp; T["exp"] += exp; T["bill"] += imp * buy - exp * sell

print(f"reference: load {T['load']:.1f} kWh, generation {T['gen']:.1f} kWh, battery in {T['bin']:.1f} / out {T['bout']:.1f} kWh, "
      f"import {T['imp']:.3f} kWh, export {T['exp']:.3f} kWh, total billed {T['bill']:.4f}")
