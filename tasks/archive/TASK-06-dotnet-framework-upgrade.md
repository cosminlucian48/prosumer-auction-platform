# TASK-06: Upgrade Target Framework to .NET 8

**Epic**: [EPIC-01: Project Configuration & Secrets Management](EPIC-01-project-configuration-secrets.md)  
**Priority**: Medium  
**Complexity**: Low  
**Status**: Completed (2026-04-14)  
**Depends on**: Nothing (standalone)

---

## Problem

`ProsumerAuctionPlatform.csproj` targets `net6.0`:

```xml
<TargetFramework>net6.0</TargetFramework>
```

.NET 6 reached end-of-life in November 2024. Every `dotnet build` emits a warning:

```
NETSDK1138: The target framework 'net6.0' is out of support.
```

The build output in `bin/Debug/net6.0/` reflects the old target. The container already
uses a .NET SDK image capable of `net8.0`.

---

## Solution

### 1. Update `ProsumerAuctionPlatform.csproj`

```xml
<TargetFramework>net8.0</TargetFramework>
```

### 2. Update `global.json` (if present and pinned)

Check `global.json` — it currently reads:

```json
{ "sdk": { "version": "6.0.xxx" } }
```

Update to an installed .NET 8 SDK version, or use `rollForward: "latestMajor"`:

```json
{
  "sdk": {
    "version": "8.0.0",
    "rollForward": "latestFeature"
  }
}
```

### 3. Update `Dockerfile`

If the `FROM` line pins a specific runtime version, update it:

```dockerfile
# Before
FROM mcr.microsoft.com/dotnet/sdk:6.0 AS build

# After
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
```

Check both `build` and `runtime`/`dev` stages in the multi-stage Dockerfile.

### 4. Update NuGet package versions (if needed)

Some packages already reference `net8.0` compatible versions (e.g.
`Microsoft.Extensions.Configuration 8.0.0` — already correct). Verify no package has
a `net6.0`-only constraint:

```sh
dotnet list package --outdated
```

If `ActressMas.dll` is a local binary reference (`<HintPath>ActressMas.dll</HintPath>`),
verify it is compiled against `netstandard2.0` or `net6.0+`. If it's `net6.0`-only,
contact the library vendor or recompile against `net8.0` before proceeding.

### 5. Clean and rebuild

```sh
dotnet clean
dotnet build ProsumerAuctionPlatform.sln
```

Verify `bin/Debug/net8.0/` is populated and `NETSDK1138` warning is gone.

---

## Files to Change

| File | Change |
|------|--------|
| `ProsumerAuctionPlatform.csproj` | `net6.0` → `net8.0` |
| `global.json` | SDK version → 8.x |
| `Dockerfile` | Base image SDK/runtime tags → 8.0 |

---

## Acceptance Criteria

- `dotnet build ProsumerAuctionPlatform.sln` produces 0 errors and 0 `NETSDK1138` warnings.
- `dotnet run` launches the simulation successfully under `net8.0`.
- `docker compose build` succeeds; container runs with `net8.0` runtime.
- `bin/Debug/net8.0/` is the output directory.

---

## Risks

- **ActressMas.dll** is a pre-compiled local binary. If it was built against `net6.0`
  exclusively (not `netstandard2.0`), it may fail to load under `net8.0`. Test with
  `dotnet run` before proceeding with Docker. If it fails, keep `net6.0` as target and
  raise the issue with the ActressMas maintainer.
- Remove the old `bin/Debug/net6.0/` directory from any `.dockerignore` or `.gitignore`
  exemptions that referenced it explicitly.

---

## Notes

- `DissertationProsumerAuctions.sln` already targets `net8.0` (see `bin/Debug/net8.0/`
  output) but fails to build (exit 1). This task targets `ProsumerAuctionPlatform.sln`
  which builds cleanly.
- After upgrading, enable C# 12 language features if desired by adding
  `<LangVersion>12</LangVersion>` to the project file. Primary constructors and collection
  expressions are useful for the refactors planned in EPIC-02.
