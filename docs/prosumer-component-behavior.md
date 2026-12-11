# Prosumer Component Behavior

Documents the runtime behavior of a `ProsumerAgent` for each supported capability combination,
derived directly from the source code (as of 2026-04-16).

Config location: `appsettings.json → Prosumers[].Capabilities`

---

## Component overview

| Component | Agent class | Capability flag | Required |
|-----------|-------------|-----------------|----------|
| Load | `ProsumerLoadAgent` | `HasLoad` | **Yes** — `HasLoad = false` is rejected at startup by `ConfigurationService` |
| Generator | `ProsumerGeneratorAgent` | `HasGenerator` | No |
| Battery | `ProsumerBatteryAgent` | `HasBattery` | No |

A prosumer is **not** registered in the world without at least a load component. Trying to configure `HasLoad = false` throws `InvalidOperationException` at startup before the simulation begins.

---

## Startup sequence (all profiles)

All profiles follow the same gate before any energy data flows:

1. `ProsumerAgent.Setup()` builds a readiness dictionary keyed by the name of every component agent it expects (based on capability flags), plus the `EnergyMarketAgent`.
2. Each component agent calls `Send(_myProsumerName, ComponentReady)` from its own `Setup()`.
3. `EnergyMarketAgent` broadcasts `FindProsumers` on startup, which also marks the market as ready in the prosumer's gate.
4. Once **all** expected entries in the readiness dictionary are `true`, the prosumer sends `ProsumerStart` to all its component agents (not the market).
5. Each component agent responds to `ProsumerStart` by making its first database read and sending the initial reading back.

> If a component is not registered in the world (because the capability flag is false), no `ComponentReady` message ever arrives for it — and the gate never expects one either, because `HasXxx = false` skips that key entirely. The prosumer does **not** deadlock.

---

## Profile 1 — Load only (`HasLoad = true`, `HasGenerator = false`, `HasBattery = false`)

```json
"Capabilities": { "HasBattery": false, "HasGenerator": false, "HasLoad": true }
```

### Agents registered in the world
- `ProsumerAgent`
- `ProsumerLoadAgent`

### Readiness gate
Waits for: `ComponentReady` from `ProsumerLoadAgent` + `FindProsumers` from `EnergyMarketAgent`.

### Per-tick data flow
```
TickAgent → ProsumerLoadAgent (tick)
ProsumerLoadAgent → reads DB every 15 ticks → send load_update to ProsumerAgent
```

### Energy settlement
Because `_currentGeneratedEnergyTotal` is always `0.0` (no generator):

- `HandleLoadUpdate` receives the load reading, adds it to `_currentLoadEnergyTotal`, then — because `HasGenerator = false` — immediately calls `HandleEnergyConsume()` without waiting for a paired generator reading.
- `HandleEnergyConsume()` computes `netEnergy = 0.0 - loadValue < 0` → sends `StartAuctioning` to self.
- `HandleStartAuctioning()` sees `generatedTotal (0) < loadTotal` → adds entire load to `_pendingDeficitEnergy` → calls `TryCoverPendingDeficit()`.
- `TryCoverPendingDeficit()` — `HasBattery = false` → immediately calls `BuyEnergyFromGrid(pendingDeficitEnergy)`.
- `BuyEnergyFromGrid` subtracts `deficit × gridBuyPrice` from `_currentBill` (bill goes negative = money owed to grid).

**Result per tick-window:** the full load reading is purchased from the grid at the current grid buy price. No storage, no surplus.

### Known limitations / edge cases
- If the energy market has not yet sent a price (`_currentGridBuyPrice = 0`), `BuyEnergyFromGrid` charges 0 — semantically wrong but harmless until the first price arrives.
- `_pendingSurplusEnergy` never accumulates in this profile (generation is always 0).

---

## Profile 2 — Load + Battery (`HasLoad = true`, `HasGenerator = false`, `HasBattery = true`)

```json
"Capabilities": { "HasBattery": true, "HasGenerator": false, "HasLoad": true }
```

### Agents registered in the world
- `ProsumerAgent`
- `ProsumerLoadAgent`
- `ProsumerBatteryAgent`

### Readiness gate
Waits for: `ComponentReady` from `ProsumerLoadAgent` + `ComponentReady` from `ProsumerBatteryAgent` + `FindProsumers` from `EnergyMarketAgent`.

Additionally, `ProsumerBatteryAgent.HandleProsumerStart()` immediately sends `battery_soc` with the initial 50% SOC (7.5 kWh out of 15 kWh max). This is received by `HandleBatterySOC`, which sets `_currentBatteryStorageCapacity = 7.5`.

### Per-tick data flow
```
TickAgent → ProsumerLoadAgent (tick)
ProsumerLoadAgent → reads DB every 15 ticks → load_update → ProsumerAgent

ProsumerAgent → store / consume → ProsumerBatteryAgent
ProsumerBatteryAgent → energy_stored / energy_consumed / battery_soc → ProsumerAgent
```

### Energy settlement — deficit path (all load, no generation)
Since there is no generator, generation is always 0:

1. Load reading arrives → `_currentLoadEnergyTotal += loadValue` → `HasGenerator = false` path → `HandleEnergyConsume()` immediately.
2. Net energy is negative → `StartAuctioning` → `HandleStartAuctioning()` → `_pendingDeficitEnergy += deficit`.
3. `TryCoverPendingDeficit()`:
   - If `_currentBatteryStorageCapacity > 0` → sends `consume <deficit>` to `ProsumerBatteryAgent`.
   - Battery discharges up to `min(currentCapacity, requested)`, replies `energy_consumed <amount>` and new `battery_soc`.
   - `HandleEnergyConsumed()`: reduces `_pendingDeficitEnergy` and `_outstandingConsumeRequest` by the amount consumed. If the battery could not cover everything (`_outstandingConsumeRequest > 0`), buys the remainder from the grid. Calls `TryCoverPendingDeficit()` again for any remaining deficit.
   - If `_currentBatteryStorageCapacity == 0` → buys the full deficit from the grid directly.

### Energy settlement — surplus path
This profile generates no surplus (generation = 0). `_pendingSurplusEnergy` will never be non-zero. The surplus path inside `TryStorePendingSurplus` is never exercised.

### Back-pressure gate
`_outstandingConsumeRequest > 0` blocks new consume requests until the battery replies. This prevents double-counting if load updates arrive faster than the battery round-trip.

### Known limitations / edge cases
- Once the battery is fully depleted (`_currentCapacity = 0`), the prosumer falls back entirely to grid purchases each tick until there is surplus energy to recharge — but since there is no generator in this profile, the battery never recharges. The battery starts at 50% SOC (7.5 kWh) and drains monotonically.
- Without a generator, the battery is a one-way buffer. This profile is only useful for scenarios where the battery is pre-charged externally (initial SOC) and acts as a peak-shaving reserve.

---

## Profile 3 — Load + Generator (`HasLoad = true`, `HasGenerator = true`, `HasBattery = false`)

```json
"Capabilities": { "HasBattery": false, "HasGenerator": true, "HasLoad": true }
```

### Agents registered in the world
- `ProsumerAgent`
- `ProsumerLoadAgent`
- `ProsumerGeneratorAgent`

### Readiness gate
Waits for: `ComponentReady` from `ProsumerLoadAgent` + `ComponentReady` from `ProsumerGeneratorAgent` + `FindProsumers` from `EnergyMarketAgent`.

### Per-tick data flow
```
TickAgent → ProsumerLoadAgent    (tick)
TickAgent → ProsumerGeneratorAgent (tick)

ProsumerLoadAgent    → reads DB every 15 ticks → load_update       → ProsumerAgent
ProsumerGeneratorAgent → reads DB every 15 ticks → generation_update → ProsumerAgent
```

### Synchronisation flag logic
Because both agents send updates independently and asynchronously, the prosumer uses a toggle-flag mechanism to wait for **both** readings before settling:

- `HandleLoadUpdate`: toggles `_flagMessageFromLoadAgent`, then compares it with `_flagMessageFromGeneratorAgent`. If they are equal, both have updated since the last settlement → calls `HandleEnergyConsume()`.
- `HandleGenerationUpdate`: same logic with `_flagMessageFromGeneratorAgent`.
- `HandleEnergyConsume()` is called only when the flags agree (i.e., each agent has sent exactly one update since the last settlement).

> **Important:** The flags start at `false / false` (equal), but `HandleEnergyConsume()` checks `Math.Abs(netEnergy) > double.Epsilon` before sending `StartAuctioning`. At tick 0 both totals are 0, net = 0, so no settlement fires — the window is reset cleanly.

### Energy settlement — surplus path (generation > load)
1. Both readings arrive → `HandleEnergyConsume()` → `StartAuctioning`.
2. `_currentGeneratedEnergyTotal > _currentLoadEnergyTotal` → `excessEnergy = gen - load` → `_pendingSurplusEnergy += excess`.
3. `TryStorePendingSurplus()` — `HasBattery = false` → immediately sells the surplus to the grid at `gridSellPrice`.
4. `_currentBill += excessEnergy × gridSellPrice` (bill goes positive = revenue).
5. `ResetEnergyWindow()` zeroes both totals.

### Energy settlement — deficit path (load > generation)
1. Both readings arrive → `HandleEnergyConsume()` → `StartAuctioning`.
2. `_currentLoadEnergyTotal > _currentGeneratedEnergyTotal` → `energyDeficit = load - gen` → `_pendingDeficitEnergy += deficit`.
3. `TryCoverPendingDeficit()` — `HasBattery = false` → immediately buys the deficit from the grid at `gridBuyPrice`.
4. `_currentBill -= energyDeficit × gridBuyPrice` (bill goes negative = cost).
5. `ResetEnergyWindow()` zeroes both totals.

### Known limitations / edge cases
- If one component agent's tick fires multiple times before the other responds (e.g., load agent is slower), the toggle-flag mechanism still prevents premature settlement — the flags only agree after exactly one update from each side.
- However, if one agent sends two updates before the other sends one, the flags will be `equal` again after the second update, triggering an extra settlement with stale data from the slower agent. This is a known timing sensitivity in the current design.
- Surplus is sold immediately to the grid at `2× buyPrice` (`_currentGridSellPrice = _currentGridBuyPrice * 2`). There is no storage to absorb peaks.

---

## Profile 4 — Load + Generator + Battery (`HasLoad = true`, `HasGenerator = true`, `HasBattery = true`)

```json
"Capabilities": { "HasBattery": true, "HasGenerator": true, "HasLoad": true }
```

### Agents registered in the world
- `ProsumerAgent`
- `ProsumerLoadAgent`
- `ProsumerGeneratorAgent`
- `ProsumerBatteryAgent`

### Readiness gate
Waits for: `ComponentReady` from all three component agents + `FindProsumers` from `EnergyMarketAgent`.

`ProsumerBatteryAgent` sends initial `battery_soc` with 50% SOC on `ProsumerStart` → `_currentBatteryStorageCapacity = 7.5 kWh`.

### Per-tick data flow
```
TickAgent → ProsumerLoadAgent      (tick)
TickAgent → ProsumerGeneratorAgent (tick)
TickAgent → ProsumerBatteryAgent   (tick, no-op currently)

ProsumerLoadAgent      → load_update       → ProsumerAgent  (every 15 ticks)
ProsumerGeneratorAgent → generation_update → ProsumerAgent  (every 15 ticks)

ProsumerAgent → store   → ProsumerBatteryAgent
ProsumerAgent → consume → ProsumerBatteryAgent
ProsumerBatteryAgent → energy_stored / battery_maximum_capacity / energy_consumed / battery_soc → ProsumerAgent
```

### Energy settlement — surplus path (generation > load)

1. Both readings arrive, flags agree → `HandleEnergyConsume()` → `StartAuctioning`.
2. `excessEnergy = gen - load` → `_pendingSurplusEnergy += excess`.
3. `TryStorePendingSurplus()` — `HasBattery = true`:
   - If no outstanding store request: sends `store <pendingSurplus>` to `ProsumerBatteryAgent`.
   - Sets `_outstandingStoreRequest = _pendingSurplusEnergy` (back-pressure gate).
4. Battery processes `StoreEnergy`:
   - `availableCapacity = maxCapacity (15) - currentCapacity`
   - `storedEnergy = min(availableCapacity, energyToStore)`
   - Sends `energy_stored <storedEnergy>` → prosumer reduces `_pendingSurplusEnergy` by stored amount.
   - Sends updated `battery_soc`.
   - If battery was full (`availableCapacity < energyToStore`): sends `battery_maximum_capacity <overflow>`.
5. `HandleBatteryAtMaximumCapacity()` — if overflow > 0: sells overflow directly to the grid at `gridSellPrice`. Then calls `TryStorePendingSurplus()` for any remaining pending surplus (which will be near zero after overflow handling).

**Net effect:** surplus is stored in the battery first. Overflow beyond 15 kWh capacity is sold to the grid. Revenue is credited to `_currentBill`.

### Energy settlement — deficit path (load > generation)

1. Both readings arrive → `HandleEnergyConsume()` → `StartAuctioning`.
2. `energyDeficit = load - gen` → `_pendingDeficitEnergy += deficit`.
3. `TryCoverPendingDeficit()` — `HasBattery = true`:
   - If `_currentBatteryStorageCapacity > 0`: sends `consume <deficit>` to battery.
   - If battery SOC is 0: buys full deficit from grid immediately.
4. Battery processes `ConsumeEnergy`:
   - `energyConsumed = min(currentCapacity, energyToConsume)`
   - Sends `energy_consumed <energyConsumed>` and updated `battery_soc`.
5. `HandleEnergyConsumed()`:
   - Reduces `_pendingDeficitEnergy` and `_outstandingConsumeRequest` by `energyConsumed`.
   - If battery could not cover everything (`_outstandingConsumeRequest > 0`): buys remainder from grid.
   - Calls `TryCoverPendingDeficit()` again for any still-pending deficit.

**Net effect:** deficit is covered by battery discharge first. Anything the battery cannot supply is purchased from the grid. Cost is subtracted from `_currentBill`.

### Grid pricing model
```
gridBuyPrice  = last EnergyMarketPrice received from EnergyMarketAgent
gridSellPrice = gridBuyPrice × 2
```

Grid sell price is double the buy price (hardcoded multiplier in `HandleEnergyMarketPrice`). This is the only sell-to-grid compensation applied in the current implementation.

### Known limitations / edge cases
- The battery does not self-discharge. Once charged, capacity is preserved across ticks.
- Battery `_chargingEfficiency = 1` and `_dischargingEfficiency = 1` — these fields exist but are not used in the charge/discharge math yet.
- `_currentBill` accumulates across the entire simulation. It is not persisted to the database in the current implementation.
- If the grid buy price is 0 (no market price received yet), both `BuyEnergyFromGrid` and `SellEnergyToGrid` compute zero financial impact — energy physically flows but `_currentBill` is unaffected.

---

## Settlement decision tree (all profiles)

```
Load reading arrives
│
├─ HasGenerator = false → settle immediately
│       ↓
│   netEnergy = 0 - load (always negative)
│       ↓
│   Always deficit → TryCoverPendingDeficit()
│
└─ HasGenerator = true → wait for paired generator reading (toggle-flag gate)
        ↓
    netEnergy = generation - load
        │
        ├─ netEnergy > 0 (surplus) → TryStorePendingSurplus()
        │       │
        │       ├─ HasBattery = true  → send store to battery
        │       │                        overflow → sell to grid
        │       └─ HasBattery = false → sell full surplus to grid
        │
        └─ netEnergy < 0 (deficit) → TryCoverPendingDeficit()
                │
                ├─ HasBattery = true  → send consume to battery
                │                        remainder → buy from grid
                └─ HasBattery = false → buy full deficit from grid
```

---

## Capability matrix summary

| Profile | HasLoad | HasGen | HasBat | Surplus settlement | Deficit settlement | Back-pressure gate |
|---------|---------|--------|--------|--------------------|--------------------|---------------------|
| Load only | ✅ | ❌ | ❌ | N/A (no surplus possible) | Buy all from grid | None needed |
| Load + Battery | ✅ | ❌ | ✅ | N/A (no surplus possible) | Discharge battery → then grid | `_outstandingConsumeRequest` |
| Load + Generator | ✅ | ✅ | ❌ | Sell all to grid | Buy all from grid | Toggle-flag sync |
| Load + Generator + Battery | ✅ | ✅ | ✅ | Store in battery → overflow to grid | Discharge battery → remainder from grid | Toggle-flag + `_outstandingStore/ConsumeRequest` |
