# Results and MLflow

## What it does

Every run writes its results to a **run folder**. One command also copies them to a local **MLflow**
server, where runs can be compared and charted. Why it works this way:
[ADR-008](../adr/ADR-008-mlflow-for-results.md).

## How to use it

```bash
mise run mlflow        # start MLflow in the background: http://localhost:5050
mise run experiment    # run the simulation and log the result
mise run run           # run the simulation; writes the run folder, logs nothing to MLflow
mise run optimum       # the central optimum of the newest baseline (central-optimum.md)
mise run log-run       # log the newest run folder (or: mise run log-run runs/<folder> ...)
```

Label a run with environment variables, for example:

```bash
Run__Name=baseline-2-days Simulation__Days=2 mise run experiment
```

**To compare runs** in MLflow: open the experiment, tick the runs, and choose *Compare*. The `tick/…`
metrics are the charts over the day.

## Run folder

`runs/<date-time>-<name>/`, ignored by git. `run.json` is written last, so a folder without it is
incomplete.

| File | Content |
|---|---|
| `run.json` | Scenario, price day, mechanism, model settings, git commit, whether there were uncommitted changes (documentation doesn't count), start time |
| `metrics.json` | The metrics below |
| `community_ticks.csv` | One row per tick, summed over all households, with the market price and cost |
| `households.csv` | One row per household: its battery's and car's data, totals and bill |
| `household_ticks.csv` | One row per household per tick |

The run folder is the source of truth. It holds model settings only, never environment values or
secrets.

## Metrics

| Metric | Meaning |
|---|---|
| `load_kwh`, `car_kwh`, `pv_generation_kwh`, `import_kwh`, `export_kwh` | Community totals |
| `battery_in_kwh`, `battery_out_kwh` | Energy taken in and delivered by all batteries |
| `battery_charge_start_kwh`, `battery_charge_end_kwh` | Energy stored in all batteries before the first and after the last tick |
| `billed_eur` | Sum of all bills, at the households' tariffs |
| `market_cost_eur` | What the community's net energy costs on the day-ahead market |
| `battery_difference_eur` | Price of the energy missing from the batteries at the end (negative if they hold more than at the start) |
| `adjusted_market_cost_eur` | The sum of the two above |
| `overload_kwh`, `overload_cost_eur` | Energy above the cable limit, in either direction, and the charge for it |
| `total_cost_eur` | Adjusted market cost plus overload cost; **mechanisms are compared on this** ([ADR-009](../adr/ADR-009-money-flows-and-valuation.md)) |
| `gain_eur` | Only for the optimum: how much lower its total cost is than the baseline's |
| `peak_import_kw`, `peak_export_kw` | Highest **net** exchange of the whole community in one tick, as average power; its time is in `peak_…_time` |
| `max_energy_balance_error_kwh` | Largest energy balance error of any household; 0 apart from rounding |

Per tick, the files hold the same quantities plus `battery_charge_kwh` (stored at the end of the tick)
and `cost_eur`.

## In MLflow

| MLflow | Filled with |
|---|---|
| Experiment | The scenario: `Run:Scenario`, `-cars` if there are cars, and the price day, e.g. `normal-day-cars-median-spread` |
| Run name | `Run:Name`, or else the mechanism |
| Parameters | Mechanism, price day and its date, households, cable limit, overload charge, days, git commit |
| Metrics | `metrics.json`, and the community's values per tick as `tick/…` |
| Tags | Times of the peaks, run folder, uncommitted changes, whether all ticks completed; for the optimum, the baseline it is based on |
| Artifacts | All files of the run folder |

## Edge cases

- **MLflow isn't running:** the simulation still finishes and keeps its run folder; the logging step
  fails with instructions. Log it later with `mise run log-run`.
- **Already logged:** a logged folder contains `mlflow.json` and is skipped. Delete that file to log it
  again.
- **Docker stack (`mise run up`):** the app writes no run folders there, because `dotnet watch` would
  add one on every save.
- **MLflow's data** lives in the Docker volume `mlflow_data`. If it is lost, delete the `mlflow.json`
  files and log the run folders again.

## Decisions

| Date | Decision | Why |
|---|---|---|
| 2026-12-17 | Agents report to an in-memory recorder; files are written after the run | No file access inside turns, and no change to the message protocol |
| 2026-12-17 | Peaks are net at community level | That is what would flow through the shared cable |
| 2026-12-17 | Each price day is its own experiment | Costs are only comparable between runs with the same prices |
| 2026-12-17 | Port 5050, reachable from this machine only | macOS uses 5000 for AirPlay; the server has no login |
| 2026-12-17 | MLflow telemetry is switched off | Results stay local |
