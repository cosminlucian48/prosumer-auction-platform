# data/

The simulation's data: the unchanged source files (`source/`: households and market prices), the build script
(`build_database.py`, run with `mise run data`) and the SQLite database it produces
(`gecad-community.db`).

How it's built, the data model and the units: [docs/features/simulation-data.md](../docs/features/simulation-data.md).
Dataset citation and licence: [source/gecad-energy-community-v1.5/README.md](source/gecad-energy-community-v1.5/README.md).
Market prices: [source/omie-day-ahead-2023/README.md](source/omie-day-ahead-2023/README.md).
Never edit `source/`; change the script and rebuild.
