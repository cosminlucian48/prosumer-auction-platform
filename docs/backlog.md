# Backlog

Planned work and its status. The direction behind it: [thesis-direction.md](thesis-direction.md).
Owner of every item: the project owner (solo project).

## Build order

Each step keeps the simulation working and documented. Today's behaviour is the baseline, checked
by `mise run reference` ([features/simulation-run.md](features/simulation-run.md#baseline-check)).

| # | Step | Done when | Status |
|---|---|---|---|
| 1 | **Data correctness:** kW→kWh, real feed-in price, both tariffs, real PV/battery allocation with power limits; all 250 households from the dataset | A 250-household day runs with plausible totals and matches `tools/reference_model.py` exactly | ✅ Done 2026-12-17 |
| 2 | **Results output:** per-tick and per-run metrics plus an event log written to a run folder; optionally viewed in MLflow (see [results tooling](#results-tooling)) | Two runs can be compared from files | Next |
| 3 | **Option model** for battery, PV, load; a baseline strategy that reproduces today's results exactly | Identical totals before and after | Planned |
| 4 | **VPP agent and the options → decision protocol** (settle [D4](#d4-turns-per-tick-and-seeding), [D5](#d5-message-format)) | The VPP dispatches households via options | Planned |
| 5 | **Grid-operator agent** with transformer limit and flexibility requests | Congestion is detected and requests flow | Planned |
| 6 | **Mechanisms:** VPP coordination variants, market-vs-grid schemes, revenue sharing | All variants selectable by configuration | Planned |
| 7 | **Experiments and analysis:** scenarios × mechanisms, against both baselines | Results tables and charts for the thesis | Planned |
| 8 | *(Optional)* AI strategy and/or LLM household interface | Compared under the same scenarios | Optional |
| 9 | *(Optional)* Replay demo from the event log | The demo replays a recorded run | Optional |

## Open decisions

When one is decided, record it as an ADR ([overview](adr/overview.md)) and remove it here.

### D3: Distribution and mobile agents

ActressMAS can run agents across processes (TCP server, containers, `Move`, `"agent@container"`
messages). On .NET 10 this needs patching: `BinaryFormatter` (removed in .NET 9+) in
`ContainerServer/ContainerMessage.cs`, and `Thread.Abort` (throws on .NET Core+) in
`ClientServer/SocketServerLib/AbstractThread.cs`. The server also binds to `127.0.0.1` only.

- **Options:** A. not needed (single-process simulation); B. needed (replace serialisation with
  `System.Text.Json`, remove `Thread.Abort`, fix the bind address).
- **Recommendation:** A, unless distribution becomes part of the thesis.

### D4: Turns per tick and seeding

Most of the original option A is in place ([ADR-005](adr/ADR-005-simplified-core.md)): one tick per
turn, a horizon, sequential runs, identical results. Still open:
- how many turns a tick may take once the options → decision protocol needs several rounds
  (iteration until "final"; see [thesis-direction.md](thesis-direction.md#53-per-tick-protocol-options--decision));
- seeding, once anything is random (`randomOrder: true` with a seed, per-agent RNGs);
- preloading the time series instead of blocking SQLite reads;
- whether a real-time mode is wanted (`DelayAfterTurnMs` already slows a run).

### D5: Message format

Messages are strings `"action tick values…"` from `Constants/MessageTypes.cs`, parsed with
`Utils.TryParseTickValues`. ActressMAS also supports object payloads (`ContentObj`, shared by
reference, local only).

- **Options:** A. keep strings; B. typed immutable `record` payloads for new protocols (option sets,
  VPP, grid operator) and migrate old ones when convenient; C. migrate everything now.
- **Recommendation:** B, with `MasLog` extended to log `ContentObj`. Option sets make records
  attractive.

### D6: ActressMAS licence

Upstream's `LICENSE` file is Apache 2.0; every source header says GNU GPL. It matters only if this
repository is published.

- **Options:** ask the author which applies, and/or note the discrepancy in the thesis; keep the
  headers either way ([ADR-001](adr/ADR-001-vendor-actressmas-source.md)).

### Results tooling

How runs are recorded and compared (step 2).

- **Options:** run-folder files only; or files plus a local **MLflow** server (Docker Compose
  service), fed by an uploader script, for run comparison and charts (MLflow 3.18.2, Apache 2.0).
- **Recommendation:** files first as the source of truth; MLflow as an optional viewer.

### Project licence

The repository has no licence file. Choose one (or none) before publishing the code.

## Known limitations and technical debt

| Item | Why it matters | Planned fix |
|---|---|---|
| Blocking SQLite reads inside agent turns | Slows large runs; holds the turn barrier | Preload the time series (part of D4) |
| One day of data; day 2 repeats day 1 | Limits conclusions and learning strategies | A multi-day source (e.g. Ausgrid) when needed; see [research/datasets.md](research/datasets.md) |
| No wholesale market price | The VPP needs one to sell flexibility | One day of OMIE day-ahead prices (step 4–6) |
| No test project | Only end-to-end checks (energy balance, reference model) | Add a test project when the option model lands (step 3) |
| Battery efficiency treated as round-trip | Assumption from the dataset's single figure | Verify against the dataset paper or data sheets |
| Source "kW" battery capacities read as kWh | Assumption | Verify against the dataset paper |
| Parallel mode unused | Sequential only | Not planned; see ActressMAS notes in [actressmas/04-pitfalls.md](actressmas/04-pitfalls.md) |
