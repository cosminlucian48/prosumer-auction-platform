# TASK-08: Secrets & Environment Variable Hardening

**Epic**: [EPIC-01: Project Configuration & Secrets Management](EPIC-01-project-configuration-secrets.md)  
**Priority**: High  
**Complexity**: Medium  
**Status**: Completed (2026-04-14)  
**Depends on**: Nothing (standalone)

---

## Problem

### Current-state findings (2026-04-14)

- `Program.cs` reads `appsettings.json` only and then reads `SEQ_URL` directly from environment.
- `DatabaseConnection.cs` reads `DB_PATH` directly from environment and bypasses `IConfigurationService`.
- `docker-compose.yml` injects `SEQ_URL` and `DB_PATH` using ad-hoc key names.
- `App.config` still exists but is not part of the active `Microsoft.Extensions.Configuration` pipeline.
- There is no `.env.example`, so contributors do not have a canonical list of environment variables.

### 1. No environment-specific config files

`appsettings.json` is the only configuration file and is committed to source control.
Any value that differs between local dev, Docker, and future cloud environments must
either go into the single committed file or be injected as raw environment variables
with no documentation or validation.

### 2. No secrets management

The project currently has no secrets (DB path and Seq URL are not sensitive), but
that will change when:
- A real energy market API key is needed
- A production database uses connection-string credentials
- Any external service requires authentication

There is no pattern in place now, so secrets will end up hard-coded or committed.

### 3. Environment variables have no validation or documentation

`DB_PATH` and `SEQ_URL` are consumed like this in `Program.cs`:

```csharp
var seqUrl = Environment.GetEnvironmentVariable("SEQ_URL");
if (string.IsNullOrWhiteSpace(seqUrl))
    seqUrl = "http://localhost:5341";
```

- There is no equivalent typed-config binding for env vars.
- `DB_PATH` is read directly by `DatabaseConnection` without going through
  `IConfigurationService` — it bypasses the config layer entirely.
- `docker-compose.yml` env var block has no comments explaining what each var does
  or what values are valid.

---

## Solution

### 1. Standardize configuration precedence and sources

Adopt this precedence order (lowest to highest):

1. `appsettings.json` (committed defaults, non-secret)
2. `appsettings.{Environment}.json` (optional, committed only when non-secret)
3. `.env` loaded by Docker Compose and shell tooling (local developer overrides)
4. OS environment variables (CI/CD, container runtime)
5. .NET User Secrets (local sensitive values for future API keys)

Use only one naming convention for env keys: double-underscore hierarchical keys.

- `Seq__Url`
- `Database__Path`

Deprecate and remove legacy flat keys:

- `SEQ_URL`
- `DB_PATH`

### 2. Add environment-specific JSON files

Update `Program.cs` `ConfigurationBuilder` chain:

```csharp
var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Production";

var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables()          // env vars override JSON values
    .Build();
```

Create `appsettings.Development.json` for local dev (add to `.gitignore`):

```json
{
  "Seq": {
    "Url": "http://localhost:5341"
  },
  "Database": {
    "Path": "./myDatabase.db"
  }
}
```

The Docker `docker-compose.yml` sets `DOTNET_ENVIRONMENT=Development` (or `Docker`) and
injects its own overrides via env vars (`Seq__Url`, `Database__Path`).

### 3. Move runtime properties into the typed config layer

Add to `appsettings.json` (safe defaults for local non-Docker run):

```json
{
  "Seq": {
    "Url": "http://localhost:5341"
  },
  "Database": {
    "Path": "./myDatabase.db"
  }
}
```

`appsettings.Development.json` (gitignored) can override with personal values.
Docker and `.env` can override via env vars:

- `Database__Path=/data/myDatabase.db`
- `Seq__Url=http://seq:80`

`AddEnvironmentVariables()` maps `__` to `:`.

Update `IConfigurationService`:

```csharp
string SeqUrl    { get; }
string DbPath    { get; }
```

Implement in `ConfigurationService.cs`:

```csharp
public string SeqUrl => _configuration.GetValue<string>("Seq:Url", "http://localhost:5341")!;
public string DbPath => _configuration.GetValue<string>("Database:Path", "./myDatabase.db")!;
```

Update `Program.cs` to read from config service:

```csharp
Log.Logger = new LoggerConfiguration()
    .WriteTo.Seq(configService.SeqUrl)
    .CreateLogger();
```

Update `DatabaseConnection.cs` to read from config (inject or read from typed config):

```csharp
// Before (reads raw env var directly)
var dbPath = Environment.GetEnvironmentVariable("DB_PATH") ?? "myDatabase.db";

// After (reads via config layer)
var dbPath = configService.DbPath;
```

### 4. Add `.env.example` and ignore `.env`

Create a committed `.env.example` containing only non-sensitive defaults and placeholders:

```dotenv
# Runtime profile
DOTNET_ENVIRONMENT=Development

# Structured logging sink (Seq)
Seq__Url=http://localhost:5341

# SQLite path for local runs
Database__Path=./myDatabase.db
```

Add `.env` to `.gitignore` and keep `.env.example` tracked.

### 5. Add .NET User Secrets support for local sensitive values

Enable user secrets in the project file:

```xml
<PropertyGroup>
    <UserSecretsId>prosumer-auction-platform-dev</UserSecretsId>
</PropertyGroup>
```

Add to `ConfigurationBuilder` chain:

```csharp
#if DEBUG
    .AddUserSecrets<Program>()
#endif
```

This allows local developers to store secrets via:

```sh
dotnet user-secrets set "SomeApi:Key" "my-secret-key"
```

without committing them. User secrets override both JSON files and are environment-specific.

### 6. Validate required config at startup

Add a startup validation method in `ConfigurationService.cs`:

```csharp
public void Validate()
{
    if (string.IsNullOrWhiteSpace(SeqUrl))
        throw new InvalidOperationException("Config error: Seq:Url is required.");
    if (string.IsNullOrWhiteSpace(DbPath))
        throw new InvalidOperationException("Config error: Database:Path is required.");
    // Add more as config grows
}
```

Call from `Program.cs` before anything else:

```csharp
configService.Validate();
```

### 7. Document and standardize environment variables in `docker-compose.yml`

```yaml
environment:
  # Enables polling-based file watcher for bind-mounted source (required in Docker).
  DOTNET_USE_POLLING_FILE_WATCHER: "1"
  # Restart the watch process on any code change that requires a full rebuild.
  DOTNET_WATCH_RESTART_ON_RUDE_EDIT: "true"
  # Selects the appsettings.{env}.json overlay file.
  DOTNET_ENVIRONMENT: "Docker"
  # Seq structured log ingest endpoint (internal Docker network address).
  Seq__Url: "${Seq__Url:-http://seq:80}"
  # SQLite database file path inside the db_data Docker volume.
  Database__Path: "${Database__Path:-/data/myDatabase.db}"
```

Note: Renaming `SEQ_URL` -> `Seq__Url` and `DB_PATH` -> `Database__Path` aligns with the
`AddEnvironmentVariables()` double-underscore convention for nested config keys. Update
the compose file and remove the old raw env var reads in `Program.cs` and
`DatabaseConnection.cs`.

### 8. Remove redundant configuration paths

- Remove direct `Environment.GetEnvironmentVariable(...)` reads from runtime code.
- Remove duplicated fallback logic for DB path once typed configuration is authoritative.
- Remove obsolete `App.config` to avoid split-brain configuration sources.

### 9. Add `.gitignore` entries

```gitignore
# Environment-specific settings (may contain local paths or dev credentials)
appsettings.Development.json
appsettings.Docker.json
appsettings.*.json
!appsettings.json

# Local environment overrides
.env
!.env.example

# .NET User Secrets are stored outside the repo by the SDK — no gitignore needed,
# but document the pattern here for contributors.
```

---

## Files to Change

| File | Change |
|------|--------|
| `Program.cs` | Extend `ConfigurationBuilder`; use `configService.SeqUrl`; add env layer |
| `Services/IConfigurationService.cs` | Add `SeqUrl`, `DbPath`, `Validate()` |
| `Services/ConfigurationService.cs` | Implement new members |
| `DatabaseConnections/DatabaseConnection.cs` | Read DB path via config, not raw env var |
| `appsettings.json` | Add `Seq:Url` and `Database:Path` sections |
| `appsettings.Development.json` | **Create** (gitignored) — local dev overrides |
| `.env.example` | **Create** canonical env var template for contributors |
| `docker-compose.yml` | Rename env vars to `Seq__Url` / `Database__Path`; add comments |
| `ProsumerAuctionPlatform.csproj` | Add `<UserSecretsId>` |
| `.gitignore` | Add `appsettings.*.json` exclusion |
| `App.config` | **Delete** (unused legacy config path) |

---

## Acceptance Criteria

- Running `dotnet run` locally (no Docker) reads Seq and DB path from `appsettings.json`
  or `appsettings.Development.json` — no need to set environment variables manually.
- Running in Docker uses `Seq__Url` and `Database__Path` env vars from compose file.
- `.env.example` documents all supported runtime env vars for local developers.
- Removing `Seq__Url` from compose triggers the startup validation error message, not a
  silent null-reference exception.
- `appsettings.Development.json` is in `.gitignore` and never appears in `git status`.
- `DatabaseConnection.cs` no longer calls `Environment.GetEnvironmentVariable("DB_PATH")`
  directly.
- `Program.cs` no longer calls `Environment.GetEnvironmentVariable("SEQ_URL")` directly.
- `App.config` is removed.
- `README.md` contains a clear config precedence explanation and a quick decision tree
  describing where to define each property.

---

## Notes

- Do not move existing `appsettings.json` values (delays, prosumer count) — they are
  not secrets and committing them is correct.
- If a future cloud deployment (Azure App Service, AKS) is added, the
  `AddEnvironmentVariables()` call already covers App Settings injection from Azure —
  no code change will be needed.
- The `docker-compose.yml` env var rename is a breaking change for anyone with existing
  shell scripts using the old variable names (`SEQ_URL`, `DB_PATH`). Document in
  `README.md` or `CHANGELOG.md`.

## Implementation Notes (2026-04-14)

- Configuration source precedence is implemented in `Program.cs` as:
  `appsettings.json` -> `appsettings.{DOTNET_ENVIRONMENT}.json` -> environment variables -> User Secrets (Debug).
- Runtime code no longer reads `SEQ_URL` / `DB_PATH` directly from environment variables.
- The README now includes:
  - a source-of-truth property matrix,
  - a quick decision tree for where each property should be defined,
  - examples for local secrets (`dotnet user-secrets`) and Docker secrets (`.env`).
