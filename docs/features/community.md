# Community composition

## What it does

Decides which households take part in a run and which components they have. Code:
`Services/Community.cs`, used by `Program.cs` before the world is built.

## Rules

Two mutually exclusive sources:

| Source | When | Households |
|---|---|---|
| **Dataset** (default) | `Prosumers` is empty | All 250 households of the dataset, or the ids in `Simulation:HouseholdIds`. Each gets its real PV flag and battery (or none) from the `Household` and `BatteryModel` tables, and its electric car from `ElectricCar` |
| **Manual** | `Prosumers` has entries | Exactly the listed households, with the components and battery settings given in the configuration; for hand-made test cases |

- Every household has a load. PV and battery come from the dataset (or the manual capabilities).
- **Dataset batteries:** capacity, maximum charge and discharge power, and initial charge come from
  the household's battery model; the model's single efficiency is treated as round-trip, so
  charging and discharging efficiency are each √η.
- **Electric cars:** one per dataset household, unless `Simulation:ElectricCars` is `false`. Manual
  households have none.
- **Manual batteries:** the `Battery` defaults, overridden per household; power limits are optional
  (none = unlimited).
- Household names are `prosumer<N>`, with N the dataset id; it selects the household's data.

## Configuration

| Key | Default | Meaning |
|---|---|---|
| `Simulation:HouseholdIds` | `[]` = all 250 | Dataset households to simulate |
| `Simulation:ElectricCars` | `true` | Whether dataset households have their electric car |
| `Prosumers[]` | `[]` | Manual households instead of the dataset |
| `Prosumers[]:Name` | — | `prosumer<N>`, unique |
| `Prosumers[]:Capabilities` | all `true` | `HasLoad` (required), `HasGenerator`, `HasBattery` |
| `Prosumers[]:Battery` | — | Per-household overrides of the `Battery` defaults |
| `Battery:*` | 50%, 15 kWh, 1.0, 1.0, no limit | Initial charge (fraction), capacity, charging / discharging efficiency, `MaxChargeKw` / `MaxDischargeKw` (manual households only) |

## Edge cases

- `HouseholdIds` and `Prosumers` together → configuration error.
- Unknown or duplicate ids in `HouseholdIds` → configuration error.
- A manual name that isn't `prosumer<N>` → configuration error.

## How to check

```bash
mise run run                                                   # all 250: "Simulating 250 household(s) (dataset), 200 with PV, 150 with a battery, 250 with a car"
Simulation__HouseholdIds__0=1 Simulation__HouseholdIds__1=4 mise run run   # a subset
```

## Decisions

| Date | Decision | Why |
|---|---|---|
| 2026-12-17 | Default to all dataset households with their real allocation | The thesis needs the real community ([ADR-006](../adr/ADR-006-gecad-dataset-and-database.md)) |
| 2026-12-29 | One car per household, although the dataset has two | Keeps the problem easy to explain; one car already overloads the cable |
| 2026-12-17 | Keep manual households for test cases | Small, controlled scenarios |
