# Energy settlement and billing

## What it does

Every tick, each household balances its PV generation against its load and electric car: a surplus charges its battery and
the rest is exported; a deficit discharges the battery and the rest is imported. The grid agent
bills the result with the household's tariff. Message flow: [architecture.md](../architecture.md#data-flow-in-one-tick).

## Rules

- **Units:** energy is kWh per 15-minute period; the battery's state of charge is kWh.
- **Electric car:** charges at full power from its arrival on, until the trip's energy is back. What doesn't
  fit before midnight is charged after it; a run starts as if the day before was the same. To the
  household, the car is one more load, so its battery helps to charge it.
- **Net energy** = PV generation − load − car.
    - **Surplus:** `export = net − accepted` (what the battery took in).
    - **Deficit:** `import = −net − delivered` (what the battery delivered).
    - No battery, or net = 0: the battery is skipped.
- **Battery charging:** of `accepted` kWh taken in, `accepted × ChargingEfficiency` is stored,
  limited by the free capacity and by `MaxChargeKw × 0.25 h` per tick.
- **Battery discharging:** delivering `X` kWh removes `X / DischargingEfficiency` from storage,
  limited by what is stored and by `MaxDischargeKw × 0.25 h` per tick.
- **Bill** per tick: `import × buy price − export × feed-in price`, with the household's own tariff
  for the tick's period. Positive means the household pays.
- **Energy balance check** at the end, per household:
  `PV generation − load − car = (export − import) + (into battery − out of battery)`, within 1e-6. It
  checks the bookkeeping; battery losses show up as "into" being larger than what was stored.

## Edge cases

- A reading or tariff row missing from the database is logged as a warning; the reading counts as 0,
  the prices as 0.
- A household with neither PV nor battery simply imports its load and its car's energy.
- A battery reply for an unexpected tick is logged and ignored.

## Decisions

| Date | Decision | Why |
|---|---|---|
| 2026-12-11 | Battery first, then grid; one battery request at a time | The simplest correct baseline ([ADR-005](../adr/ADR-005-simplified-core.md)) |
| 2026-12-17 | Bill with each household's tariff and the dataset's feed-in price | Replaces an invented feed-in factor ([ADR-006](../adr/ADR-006-gecad-dataset-and-database.md)) |
| 2026-12-29 | A car is a daily amount of energy with a time window, without a battery level | The dataset's level is the same at the start and the end of the day, so only the trip's energy matters |
| 2026-12-17 | Battery power limits per tick | The dataset's batteries are power-limited (e.g. 2 kW → 0.5 kWh per tick) |
| 2026-12-17 | Dataset battery efficiency treated as round-trip, split evenly (√η each way) | The dataset gives one figure per model |

## Open questions

| Question | Owner |
|---|---|
| Is the dataset's battery efficiency really round-trip? | Project owner |
| How an overload charge is split among households (backlog step 5) | Project owner |
