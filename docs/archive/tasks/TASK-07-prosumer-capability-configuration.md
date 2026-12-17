# TASK-07: Prosumer Capability Configuration in appsettings

**Epic**: [EPIC-01: Project Configuration & Secrets Management](EPIC-01-project-configuration-secrets.md)  
**Priority**: Medium  
**Complexity**: Medium  
**Status**: Completed (validated 2026-04-16)  
**Depends on**: TASK-01 (ProsumerCapabilities record)

---

## Problem

Prosumer composition is still too coarse-grained. The project now supports a single shared
capability profile via `ProsumerDefaults`, but all prosumers still receive the same setup.
That means you cannot express common simulation scenarios such as:

- `prosumer1` has battery + generator + load
- `prosumer2` has generator + load only
- `prosumer3` is load-only

without editing C# code.

`appsettings.json` needs an explicit list of prosumer definitions so startup composition is
fully configuration-driven on a per-prosumer basis.

---

## Solution

### 1. Replace the single shared profile with an explicit `Prosumers` list

```json
{
  "EnergyLoadRateNumberOfDelays": 45,
  "EnergyGenerationRateNumberOfDelays": 45,
  "EnergyPriceNumberOfDelays": 45,
  "EnergyMarketParticipantsSignUpInterval": 3,
  "Delay": 1500,

  "Prosumers": [
    {
      "Name": "prosumer1",
      "Capabilities": {
        "HasBattery": true,
        "HasGenerator": true,
        "HasLoad": true,
        "HasAuction": false
      }
    },
    {
      "Name": "prosumer2",
      "Capabilities": {
        "HasBattery": false,
        "HasGenerator": true,
        "HasLoad": true,
        "HasAuction": false
      }
    },
    {
      "Name": "prosumer3",
      "Capabilities": {
        "HasBattery": false,
        "HasGenerator": false,
        "HasLoad": true,
        "HasAuction": false
      }
    }
  ]
}
```

`HasAuction` remains a placeholder until EPIC-04 lands, but it should stay in the config
shape so startup composition does not need to change again later.

### 2. Add a typed prosumer definition model

Create `Services/ProsumerDefinitionOptions.cs`:

```csharp
namespace ProsumerAuctionPlatform.Services
{
    public class ProsumerDefinitionOptions
    {
        public string Name { get; set; } = string.Empty;
        public ProsumerCapabilitiesOptions Capabilities { get; set; } = new();
    }
}
```

`ProsumerCapabilitiesOptions` remains as the nested options type for the capability flags.

### 3. Add `GetProsumerDefinitions()` to `IConfigurationService`

```csharp
IReadOnlyList<ProsumerDefinition> GetProsumerDefinitions();
```

Implement in `ConfigurationService.cs`:

```csharp
public IReadOnlyList<ProsumerDefinition> GetProsumerDefinitions()
{
    var options = new List<ProsumerDefinitionOptions>();
    _configuration.GetSection("Prosumers").Bind(options);

    if (options.Count == 0)
        throw new InvalidOperationException("Config error: at least one prosumer must be defined in Prosumers.");

    return options.Select(MapAndValidateProsumer).ToList();
}
```

Each entry should validate:

- `Name` is required and unique
- `Capabilities.HasLoad` must remain `true` for now

### 4. Read the prosumer list in `Program.cs`

```csharp
var prosumerDefinitions = configService.GetProsumerDefinitions();
foreach (var prosumer in prosumerDefinitions)
{
    var prosumerAgent = new ProsumerAgent(prosumer.Capabilities);
    world.AddProsumer(prosumerAgent, prosumer.Name, prosumer.Capabilities);
}
```

### 5. Keep runtime dynamism out of scope for this task

This task is about startup composition only. Adding or removing prosumers while the world is
already running should be handled by a separate epic so startup composition can stay simple
and reliable.

### 6. Environment-specific override (optional, stage-2)

For CI or scenario-specific runs, allow the entire `Prosumers` section to be overridden via
`appsettings.Development.json` or environment-specific JSON.

```json
{
  "Prosumers": [
    {
      "Name": "prosumer1",
      "Capabilities": {
        "HasBattery": false,
        "HasGenerator": true,
        "HasLoad": true,
        "HasAuction": false
      }
    }
  ]
}
```

The `ConfigurationBuilder` chain (base file → environment-specific file → env vars)
handles the merge automatically once the JSON files are wired in TASK-08.

---

## Files to Change

| File | Change |
|------|--------|
| `appsettings.json` | Replace shared defaults with a `"Prosumers"` array |
| `Services/ProsumerCapabilitiesOptions.cs` | Keep capability flag binding type |
| `Services/ProsumerDefinitionOptions.cs` | **Create** typed startup prosumer definition model |
| `Services/IConfigurationService.cs` | Replace `GetProsumerCapabilities()` with `GetProsumerDefinitions()` |
| `Services/ConfigurationService.cs` | Bind, validate, and map per-prosumer definitions |
| `Program.cs` | Iterate configured prosumers instead of `NumberOfProsumers` |
| `World.cs` | Continue composing each prosumer from the provided definition |

---

## Acceptance Criteria

- [x] `appsettings.json` can define multiple prosumers with different capability combinations.
- [x] A startup config containing one load-only prosumer and one battery-backed prosumer builds
      and starts without code changes.
- [x] Duplicate prosumer names fail validation with a clear startup error.
- [x] Any prosumer entry with `HasLoad = false` fails validation with a clear startup error.
- [x] Build: 0 errors.

## Implementation Snapshot (2026-04-16)

### Files Created
- `Models/ProsumerDefinition.cs` — record with Name, Capabilities, HasAuction
- `Services/ProsumerDefinitionOptions.cs` — binding model for JSON deserialization

### Files Modified
- `appsettings.json` — heterogeneous `Prosumers` array with 3 example prosumers
- `Services/IConfigurationService.cs` — added `GetProsumerDefinitions()` method
- `Services/ConfigurationService.cs` — full implementation with:
  - **Lazy loading**: Parse/validate only on first call
  - **Caching**: Store result in `_prosumerDefinitions` field for instant subsequent access
  - **Validation**: Enforce unique names, HasLoad requirement, non-empty Name
  - `NumberOfProsumers` now derives from prosumer list count
- `Program.cs` — startup loop changed from fixed count + shared profile to dynamic list iteration

### Configuration Structure
```json
"Prosumers": [
  {
    "Name": "prosumer1",
    "Capabilities": {
      "HasBattery": true,
      "HasGenerator": true,
      "HasLoad": true,
      "HasAuction": false
    }
  },
  { "Name": "prosumer2", "Capabilities": { "HasBattery": false, ... } },
  { "Name": "prosumer3", "Capabilities": { "HasBattery": false, "HasGenerator": false, ... } }
]
```

### Lazy Loading & Caching Explanation

**Lazy Loading** means configuration is parsed and validated only when first requested (usually during startup). This defers expensive operations until needed. If the method is never called, no parsing cost is incurred.

**Caching** means once the list is parsed and validated, it is stored in the `_prosumerDefinitions` field. Subsequent calls return the cached result instantly without re-parsing. This is safe because configuration is immutable once the application starts.

The pattern:
```csharp
if (_prosumerDefinitions != null)  // Cache check
    return _prosumerDefinitions;   // Return cached result
// ... parse and validate only if cache is empty ...
_prosumerDefinitions = definitions; // Store in cache
return _prosumerDefinitions;        // Return newly cached result
```

Benefit: `NumberOfProsumers` and `GetProsumerCapabilities()` can call `GetProsumerDefinitions()` repeatedly without overhead. Caller code can request definitions multiple times without paying the parsing cost twice.

---

## Notes

- The current implementation delivered a shared `ProsumerDefaults` model as a safe first step,
  but this task is not complete until startup composition supports heterogeneous prosumer lists.
- Do not couple this task to runtime add/remove. Dynamic world mutation belongs in a dedicated
  follow-on epic so lifecycle, cleanup, and tick-boundary safety can be designed explicitly.
