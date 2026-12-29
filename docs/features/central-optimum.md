# Central optimum (the ideal)

## What it does

Computes the best result possible for a recorded baseline run: one planner controls every battery and
car, and knows all load, PV, trips and market prices in advance. Nobody can do that in reality, so it is
the **yardstick** for every approach, not a strategy. The money rules:
[ADR-009](../adr/ADR-009-money-flows-and-valuation.md).

## How to use it

```bash
mise run mlflow                                             # once, if MLflow isn't running
Simulation__PriceDay=large-spread mise run experiment       # record a baseline
mise run optimum                                            # its optimum, logged next to it
mise x -- uv run --script tools/optimum.py --limits 350,400,500   # only print a table for other cable limits
```

The price day is `small-spread`, `median-spread` (default) or `large-spread`. `mise run optimum` uses
the newest baseline run and writes a run folder of the same shape ([results.md](results.md#run-folder)).

## Results

250 homes with one car each, one day, cable limit 400 kW, overload charge 0.50 €/kWh.

| Price day | Total cost, baseline | Total cost, optimum | Overload | Peak import |
|---|---|---|---|---|
| `small-spread` (2023-01-17) | €1,173.31 | €23.62 | 2,249 → 0 kWh | 1,226 → 400 kW |
| `median-spread` (2023-02-02) | €2,058.35 | €855.50 | 2,249 → 0 kWh | 1,226 → 400 kW |
| `large-spread` (2023-01-20) | €1,920.20 | €486.85 | 2,249 → 0 kWh | 1,226 → 400 kW |

€1,124.61 of each baseline cost is the overload charge, whose size is our own choice. Compare the
overload in kWh as well.

### Which cable limits are interesting

The median price day, for the same baseline:

| Limit | Overload, baseline | Overload, optimum | Market cost, optimum |
|---|---|---|---|
| 250 kW | 2,961 kWh | 897 kWh | €876.55 |
| 300 kW | 2,706 kWh | 42 kWh | €898.60 |
| 350 kW | 2,468 kWh | 0 | €873.40 |
| **400 kW** (default) | 2,249 kWh | 0 | €855.50 |
| 500 kW | 1,857 kWh | 0 | €826.12 |
| 600 kW | 1,486 kWh | 0 | €804.21 |
| none | 0 | 0 | €757.31 |

- **The cable is big enough, if the homes coordinate.** From 350 kW on, everything fits; without
  coordination the street needs 1,226 kW.
- **Following the price alone makes it worse:** without a limit, the ideal plan peaks at about 3,200 kW,
  because everyone uses the cheapest hours.
- **Limits to compare:** 350 kW (barely fits), 400 kW (default) and 500 kW (comfortable). Below 350 kW not
  even the ideal fits, which says more about the cable than about the agents.

## Rules

- Load, PV and trips stay as recorded. Batteries and cars keep their limits from the simulation.
- A car regains its trip's energy every day while it is at home; it never delivers energy back.
- A battery ends as full as it started. Unlike in the baseline, it may charge from the grid and deliver
  to it.
- `billed_eur` and `cost_eur` are copied from the baseline and mean nothing for the optimum.

## How it works

- Homes share the cable, so all batteries and cars are planned together in one linear program
  (`tools/optimum.py`, solved with SciPy's HiGHS in about 10 seconds).
- Before solving, the script recomputes all baseline metrics from the recorded ticks and stops if they
  differ from the simulation's. That also checks the simulation's metrics independently.
- Quarter hours of the same hour have the same price, so several plans can be equally cheap. The **cost**
  is exact; without a limit, the **peak** is that of the plan the solver happened to choose.

## Limitations

- Perfect knowledge of the day: no real approach can reach it for certain.
- No grid fees, taxes or battery wear ([ADR-009](../adr/ADR-009-money-flows-and-valuation.md#consequences)).
