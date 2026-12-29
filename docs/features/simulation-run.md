# Simulation run

## What it does

Runs the community for a fixed number of simulated days, then logs a summary and exits. Runs are
repeatable: the same configuration and data always give the same results.

## Rules

- One **tick** = one 15-minute period; a run lasts `Simulation:Days` × 96 ticks.
- `TickAgent` broadcasts `tick n` from `ActDefault`, once per turn; there are no timers.
- The world runs **sequentially in insertion order** (`parallel: false, randomOrder: false`) for
  `ticks + 10` turns, then calls `SimulationFinished` and `Start()` returns.
- `Simulation:DelayAfterTurnMs` only slows a run down for watching; it doesn't change results.

## Running

```bash
mise run run    # on the host, with fnox values; a 250-household day takes a few seconds
mise run up     # Docker stack: the same run, logs also in Seq at http://localhost:5341
mise run down   # stop the stack
```

## Output

- **Run folder:** the results as files, and optionally in MLflow; see [results.md](results.md).
- **Console** (Information and above): the run settings, then the end summary:
    - `Community:` totals for all households (load, cars, PV generation, battery in/out, import, export);
    - `Energy balance OK for all N households`, or an error naming how many failed;
    - `Grid summary:` ticks settled, total import/export, net from grid, total billed.
- **Seq** (Debug and above): additionally every message, per-household `Summary prosumer…` lines,
  per-household `Grid bill …` lines, and a per-tick grid line.

## Baseline check

`mise run reference` runs `tools/reference_model.py`, an independent plain-loop implementation of
the baseline rules. With all dataset households, its totals and total bill must equal the
simulation's `Community:` and `Grid summary:` lines.

One day, 250 households:

| | Import | Export | Total billed |
|---|---|---|---|
| With cars (default) | 6,056.585 kWh | 341.492 kWh | 1,154.1227 € |
| Without cars | 3,398.087 kWh | 341.492 kWh | 596.1811 € |

Without cars: `Simulation__ElectricCars=false mise run run`, against
`python3 tools/reference_model.py data/gecad-community.db --no-cars`.

`mise run test` runs whole days with all agents and checks these totals automatically, plus that every car
is charged in time and only at home, that energy balances, and that batteries stay within their capacity.

## Decisions

| Date | Decision | Why |
|---|---|---|
| 2026-12-11 | Turn-based ticks with a fixed horizon, sequential execution | Repeatable runs that end by themselves ([ADR-005](../adr/ADR-005-simplified-core.md)) |
| 2026-12-17 | Per-message and per-household logs at Debug (Seq only) | Keeps the console readable with 250 households |
| 2026-12-17 | Keep an independent reference model | Proves refactorings don't change the baseline |

## Open questions

| Question | Owner |
|---|---|
| Turns per tick once the protocol needs several rounds ([VPP protocol](../backlog.md#vpp-protocol)) | Project owner |
