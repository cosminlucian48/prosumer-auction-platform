# Central optimum

## What it does

Computes the best result possible for a recorded baseline run: one planner controls every battery and
knows all load, PV and market prices in advance. No real VPP can do that, so it is an **upper bound**
for every mechanism, not a strategy. Who pays whom, and why the result is measured this way:
[ADR-009](../adr/ADR-009-money-flows-and-valuation.md).

## How to use it

```bash
mise run mlflow                                             # once, if MLflow isn't running
Simulation__PriceDay=large-spread mise run experiment       # record a baseline
mise run optimum                                            # its optimum, logged next to it
```

The price day is `small-spread`, `median-spread` (default) or `large-spread`. `mise run optimum` uses
the newest baseline run and writes a run folder of the same shape
([results.md](results.md#run-folder)).

## Results

250 households, one day. The gain is the difference in **adjusted market cost**.

| Price day | Baseline | Optimum | Largest possible gain | Peak import |
|---|---|---|---|---|
| `small-spread` (2023-01-17) | €21.06 | €1.23 | €19.83 | 373 → 950 kW |
| `median-spread` (2023-02-02) | €525.54 | €434.84 | €90.70 | 373 → 933 kW |
| `large-spread` (2023-01-20) | €375.42 | €149.80 | €225.63 | 373 → 995 kW |

**The optimum ignores the shared cable.** Batteries all charge in the cheapest hours, which raises the
peak far above the baseline's. A one-off calculation with a limit on the community's net exchange
shows what respecting a cable limit would cost:

| Limit | Gain left, `small-spread` | Gain left, `median-spread` | Gain left, `large-spread` |
|---|---|---|---|
| none | €19.8 | €90.7 | €225.6 |
| 600 kW | €19.3 | €89.1 | €218.8 |
| 373 kW (the baseline's peak) | €16.9 | €82.4 | €203.0 |
| 250 kW | €12.3 | €60.9 | €154.6 |
| 150 kW | €6.3 | €30.1 | €84.2 |

So there is something to gain on every price day, and following the price and protecting the cable really do pull in
different directions.

## Rules

- **Batteries only.** Load and PV stay as recorded.
- **Same limits as in the simulation:** capacity, charging and discharging power, efficiencies, and the
  charge at the start.
- Unlike in the baseline, a battery may also charge from the grid and deliver to it.
- **Households keep their baseline bill.** `billed_eur` and `cost_eur` are copied from the baseline; the
  VPP's gain isn't shared yet.

## How it works

- Without a limit that households share, their batteries don't affect each other. The optimum is
  therefore one small linear program per battery (`tools/optimum.py`, solved with SciPy's HiGHS).
- Before solving, the script recomputes all baseline metrics from the recorded ticks and stops if they
  differ from the simulation's. That also checks the simulation's metrics independently.
- Quarter hours of the same hour have the same price, so several schedules can be equally cheap. The
  **cost** is exact; the **peak** is that of the schedule the solver happened to choose.

## Limitations

- Perfect foresight: real gains will be lower.
- No grid fees or taxes, so energy traded through the grid looks cheaper than it is
  ([ADR-009](../adr/ADR-009-money-flows-and-valuation.md#consequences)).
- No battery wear.
- The cable limit isn't part of the script yet; the second table came from a throwaway
  calculation. It comes with [backlog step 4](../backlog.md#step-4-the-shared-cable).
