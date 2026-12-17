# Prosumer Auction Platform

**A Multi-Agent Energy Trading Simulation for Dissertation Research**

## Project Overview

A dissertation project: a multi-agent simulation of households (**prosumers**) that consume,
generate and store energy, built on the [ActressMAS](https://github.com/florinleon/ActressMas)
.NET framework. The long-term aim is to study energy trading between prosumers (auctions,
negotiation, coalitions). The code currently implements the **core**, on which those will be
built:

- Prosumers with separate **load, generator and battery agents**, driven by 15-minute data
  for 250 households.
- A simple **grid** that supplies and buys energy and bills each household.
- A repeatable, turn-based run that stops by itself and reports energy totals and bills.

How it works: [docs/simulation/README.md](./docs/simulation/README.md). Earlier designs
(AI policy, auctions, VPP, backend, dashboard) are archived in
[docs/archive/](./docs/archive/README.md).

## Getting Started

### Prerequisites

- **[mise](https://mise.jdx.dev)**: installs the project's tools from `mise.toml`
  (.NET 10 SDK, [fnox](https://fnox.jdx.dev) for configuration and secrets, `age` for keys)
- **Docker** and **Docker Compose** (for the containerised stack)
- **Git**

### First-time setup

```bash
mise install                                   # .NET 10 SDK, fnox, age
mkdir -p ~/.config/fnox
mise x -- age-keygen -o ~/.config/fnox/age.txt # your personal key (keep it private, back it up)
```

To read the project's encrypted secrets, a person with access adds your public key
(`mise x -- age-keygen -y ~/.config/fnox/age.txt`) to `recipients` in `fnox.toml` and runs
`fnox reencrypt -p age`. See [Configuration](#configuration).

### Run it

```bash
mise run up      # Docker stack: app (dotnet watch) + Seq at http://localhost:5341 + SQLite volume
mise run run     # or run the simulation directly on the host
mise run build   # build the solution
mise tasks       # list all tasks
```

The tasks wrap commands in `fnox exec`, which supplies the values from `fnox.toml` as
environment variables. Without mise activated in your shell, prefix ad-hoc commands with
`mise x --` (for example `mise x -- dotnet test`).

## Docker & Docker Compose

### Docker Setup

The project includes a `Dockerfile` with multiple build targets:

- **dev**: Development image with live-reload and watch mode enabled
- **release**: Optimized production build

### Docker Compose Configuration

The `docker-compose.yml` defines the complete development stack:

| Service | Purpose | Port |
|---------|---------|------|
| `seq` | Centralized logging and event streaming | 5341 |
| `sqlite-data` | Database volume manager | - |
| `prosumer-dev` | Main application (dev mode) | - |

**Key features**:
- **Live code reloading**: Changes to `.cs` files automatically trigger rebuilds
- **Volume management**: Source code and build artifacts in separate Docker volumes
- **Environment configuration**: the container's Seq URL and database path are set in `docker-compose.yml`
- **Cross-platform compatibility**: Works on Windows, macOS, and Linux

### Running with Docker Compose

```bash
# Start all services (with fnox values)
mise run up

# View logs
docker compose logs -f prosumer-dev

# Stop services
mise run down
```

`mise run up` is `fnox exec -- docker compose up --build`, so the values from `fnox.toml`
(policy mode, AI settings, API key) reach the container. The container's Seq URL and database
path are fixed in `docker-compose.yml`, because they belong to the Docker network.

## Project Structure

```
├── Agents/                 # Agents: Prosumer (+ load, generator, battery), Grid, Tick
├── Models/                 # Database row models
├── Services/               # Configuration (SimulationSettings)
├── Constants/              # Agent names and message types
├── DatabaseConnections/    # Database abstraction and connection logic
├── Utils/                  # Utility functions and helpers
├── data/                   # Source dataset, database build script, SQLite database
├── tools/                  # Verification tools (reference model of the baseline)
├── docs/                   # Simulation design, ActressMAS reference, archive
├── lib/ActressMas/         # ActressMAS 3.1 framework, vendored source (see its README)
├── mise.toml               # Toolchain (.NET 10, fnox, age) and tasks
├── fnox.toml               # Local settings and age-encrypted secrets
├── Dockerfile              # Container image definition
├── docker-compose.yml      # Development environment orchestration
└── Program.cs              # Application entry point
```

## Configuration

Configuration uses one .NET configuration pipeline. Later sources override earlier ones:

1. `appsettings.json`: shared defaults, committed
2. `appsettings.{DOTNET_ENVIRONMENT}.json`: optional local overrides, git-ignored
3. environment variables, normally supplied by **fnox** from `fnox.toml`

`fnox.toml` holds two kinds of entries, injected by `fnox exec` (the mise tasks do this):

- **Plain settings** such as `DOTNET_ENVIRONMENT`, `Seq__Url` and `Database__Path`, committed
  in clear text. Any setting can be overridden this way (for example `Simulation__Days`).
- **Secrets** (none are needed yet; API keys later), committed **encrypted with age**. They can only be
  read with a private key whose public key is listed in `recipients`.

Environment variables use the .NET nested-key syntax (`Simulation__Days` = `Simulation:Days`).
The simulation's own settings are listed in [docs/simulation/README.md](./docs/simulation/README.md#configuration).

```bash
fnox set SOME_API_KEY        # add or change a secret (prompts; the value is never echoed)
fnox check                    # verify everything resolves, printing no values
fnox get Seq__Url             # read one value
```

Without mise activated in your shell, prefix these with `mise x --`.

### Where to define each property

1. **A secret** (API key, token, credential)? `fnox set NAME`. It is stored encrypted in `fnox.toml`.
   Never put secrets in `appsettings*.json` or `docker-compose.yml`.
2. **Part of the simulated model** (simulation length, batteries, prosumers)? `appsettings.json`.
3. **About the environment** it runs in (environment name, endpoints, file paths)? A plain value
   in `fnox.toml`. Container-network values are set in `docker-compose.yml`.
4. **Only for your machine**? `fnox.local.toml` (git-ignored) or `appsettings.Development.json`
   (git-ignored).

## Documentation

For in-depth documentation on specific topics, refer to:

- [Documentation index](./docs/README.md)
- [Simulation design](./docs/simulation/README.md): agents, per-tick protocol, rules, data, configuration
- [ActressMAS reference](./docs/actressmas/README.md)
- [Archived pre-simplification docs](./docs/archive/README.md)

## Building & Publishing

### Build the Solution

```bash
mise run build
```

### Publish Release Build

```bash
mise x -- dotnet publish ProsumerAuctionPlatform.csproj -c Release
```

### Watch Mode (Local Development)

```bash
mise x -- fnox exec -- dotnet watch run --project ProsumerAuctionPlatform.csproj
```

## Logging & Monitoring

The application uses **Seq** for centralized structured logging:

- **Console Output**: Real-time logs visible in terminal
- **Seq Dashboard**: `http://localhost:5341` - Access complete event stream with filtering and analysis
- **Structured Logging**: All events include context (agent names, energy amounts, prices, etc.)

## Troubleshooting

### Docker Container Issues

```bash
# Rebuild images without cache
docker compose build --no-cache

# Remove all containers and volumes
docker compose down -v

# View detailed logs
docker compose logs -f prosumer-dev
```

### Build Failures

```bash
# Clean build artifacts
mise x -- dotnet clean ProsumerAuctionPlatform.sln

# Restore packages
mise x -- dotnet restore ProsumerAuctionPlatform.sln

# Check the toolchain and configuration
mise doctor
mise x -- fnox doctor
```

## Research & Citation

This is a dissertation project researching multi-agent energy trading systems. If you use this project for research or reference it in publications, please cite appropriately.

## License

This project is part of academic research. Use according to your institution's guidelines.

---

**For more detailed information**, see the [comprehensive documentation](./docs/README.md).
