# Prosumer Auction Platform

A master's dissertation project: a multi-agent simulation of households that consume, generate and
store energy, built on the [ActressMAS](https://github.com/florinleon/ActressMas) .NET framework.

**Today** the simulation runs a community of 250 households from the GECAD energy community dataset
(15-minute data for one day): each household has separate load, PV, battery and electric car agents, settles its
energy every tick (battery first, then grid), and a grid agent bills it with its own tariff. Runs
are turn-based, repeatable, and end with energy totals and bills.

**Direction:** homes with batteries share one power cable, and self-interested agents have to agree on
who charges when. The thesis compares selfish behaviour, an auction and a price negotiation ([docs/thesis-direction.md](docs/thesis-direction.md)).

Documentation: [docs/index.md](docs/index.md). Working rules: [AGENTS.md](AGENTS.md). Glossary:
[CONTEXT.md](CONTEXT.md).

## Install

Prerequisites:

- [mise](https://mise.jdx.dev): installs the project's tools from `mise.toml` (.NET 10 SDK,
  [fnox](https://fnox.jdx.dev) for settings and secrets, `age` for keys, Python for the data build, uv for the Python tools with packages);
- Docker with Docker Compose (for the container stack);
- Git.

```bash
mise install                                    # .NET 10 SDK, fnox, age, Python, uv
mkdir -p ~/.config/fnox
mise x -- age-keygen -o ~/.config/fnox/age.txt  # personal key for fnox secrets; keep it private, back it up
```

No secrets are needed yet. Secrets and settings: [docs/features/configuration.md](docs/features/configuration.md).

## Run

```bash
mise run run     # simulate on the host (a 250-household day takes a few seconds)
mise run up      # or the Docker stack: app (dotnet watch), Seq logs at http://localhost:5341, MLflow
mise run down    # stop the Docker stack
mise tasks       # list all tasks
```

The tasks wrap commands in `fnox exec`, which supplies the values from `fnox.toml` as environment
variables. Without mise activated in your shell, prefix ad-hoc commands with `mise x --`.

Choose households or days with environment variables, e.g.
`Simulation__Days=2 mise run run`; all keys: [docs/features/configuration.md](docs/features/configuration.md).

## Record and compare results

```bash
mise run mlflow        # start MLflow in the background: http://localhost:5050
mise run experiment    # simulate and log the result to MLflow
mise run optimum       # the best possible result for that run, next to it in MLflow
```

Every run also writes its files to `runs/`. Details: [docs/features/results.md](docs/features/results.md).

## Check

The checks are:

```bash
mise run build        # expect 0 warnings
mise run test         # whole simulated days, checked against known totals
mise run run          # expect "Energy balance OK for all 250 households"
mise run reference    # independent reference model: totals must equal the run's
mise run docs-check   # doc links, ADR overview, docs index, site navigation, list formatting
```

## Read the docs

```bash
mise run docs   # local site with navigation and search at http://localhost:8000; Ctrl+C stops it
```

Edits and new pages show up live. The site stays on your machine.

## Docker Compose services

| Service | Purpose | Port |
|---|---|---|
| `prosumer-dev` | The app in `dotnet watch`; the source is bind-mounted and the database is read from it | — |
| `seq` | Log viewer | 5341 |
| `mlflow` | Results of the recorded runs | 5050 |

## Data

`data/gecad-community.db` is built from the unchanged source files with `mise run data`
([docs/features/simulation-data.md](docs/features/simulation-data.md)). If you use the data, cite the
dataset (see [its README](data/source/gecad-energy-community-v1.5/README.md)).

## Project structure

```
├── AGENTS.md, CONTEXT.md   # working rules, glossary (CLAUDE.md imports AGENTS.md)
├── Program.cs, World.cs    # entry point, ActressMAS environment
├── Agents/                 # household (+ load, generator, battery, car), grid, tick agents
├── Constants/              # agent names, message types
├── Services/               # settings, community composition, run results
├── DatabaseConnections/    # read-only SQLite access
├── Utils/                  # periods, number formatting, logging helpers
├── lib/ActressMas/         # ActressMAS 3.1, vendored source
├── data/                   # source dataset, build script, SQLite database
├── tests/                  # test project
├── tools/                  # reference model, docs check, docs site, MLflow logging, central optimum
├── docs/                   # documentation (start at docs/index.md)
├── mise.toml, fnox.toml    # toolchain and tasks; settings and encrypted secrets
├── zensical.toml           # local docs site and its navigation
└── Dockerfile, docker-compose.yml
```

## Troubleshooting

```bash
mise doctor                       # toolchain ("mise is not activated" is expected; use mise run / mise x)
mise x -- fnox doctor             # settings and secrets
docker compose build --no-cache   # rebuild images
docker compose logs -f prosumer-dev
mise x -- dotnet clean ProsumerAuctionPlatform.sln
```

## Licence

No licence has been chosen yet ([backlog](docs/backlog.md#supporting-tasks)). The vendored ActressMAS
source and the dataset keep their own licences.
