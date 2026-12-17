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

- **Console** (Information and above): the run settings, then the end summary:
  - `Community:` totals for all households (load, PV generation, battery in/out, import, export);
  - `Energy balance OK for all N households`, or an error naming how many failed;
  - `Grid summary:` ticks settled, total import/export, net from grid, total billed.
- **Seq** (Debug and above): additionally every message, per-household `Summary prosumer…` lines,
  per-household `Grid bill …` lines, and a per-tick grid line.

## Baseline check

`mise run reference` runs `tools/reference_model.py`, an independent plain-loop implementation of
the baseline rules. With all dataset households, its totals and total bill must equal the
simulation's `Community:` and `Grid summary:` lines.

Current baseline (1 day, 250 households): import 3,398.087 kWh, export 341.492 kWh, total billed
596.1811 €.

## Decisions

| Date | Decision | Why |
|---|---|---|
| 2026-12-11 | Turn-based ticks with a fixed horizon, sequential execution | Repeatable runs that end by themselves ([ADR-005](../adr/ADR-005-simplified-core.md)) |
| 2026-12-17 | Per-message and per-household logs at Debug (Seq only) | Keeps the console readable with 250 households |
| 2026-12-17 | Keep an independent reference model | Proves refactorings don't change the baseline |

## Temporary

| What | Why | Replaced by |
|---|---|---|
| Results only in logs | No results output yet | Run-folder files (backlog step 2) |

## Open questions

| Question | Owner |
|---|---|
| Turns per tick once the protocol needs several rounds; seeding ([D4](../backlog.md#d4-turns-per-tick-and-seeding)) | Project owner |
| Results tooling: files only, or files + MLflow ([backlog](../backlog.md#results-tooling)) | Project owner |
