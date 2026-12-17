# ADR-008: Record every run in a run folder and in MLflow

Status: Accepted
Date: 2026-12-17
Author: Claude (drafted)
Deciders: project owner

## Context

- Results exist only as log lines, so two runs can't be compared without reading logs.
- The thesis compares many runs: mechanisms × scenarios × settings, against two references
  (the baseline and the central optimum).
- Runs must stay repeatable and must not depend on a service being up.
- The owner wants MLflow from the start rather than as a later add-on.

## Decision

- **The simulation writes a run folder** with the settings, per-run metrics and per-tick metrics. It
  doesn't know about MLflow.
- **A small Python script logs the run folder to MLflow**: settings as parameters, metrics as
  metrics, the files as artifacts. One mise command runs the simulation and then the script.
- **A local MLflow server** runs as a Docker Compose service (official image, pinned version; 3.18.2
  at the time of writing, Apache 2.0) and keeps its data in a volume.
- **The run folder is the source of truth.** If the server is down, the run still succeeds and the
  folder can be logged later.

## Alternatives considered

- **Files only:** no extra service, but comparison and charts have to be built by hand.
- **The simulation calls MLflow's REST API from C#:** no Python step, but it ties the simulation to
  a running server and needs hand-written client code; MLflow has no official .NET client.
- **Files now, MLflow later:** postpones the naming of experiments, parameters and metrics, so early
  runs would not be comparable with later ones.

## Consequences

- ✅ Runs can be compared and charted from the first recorded one.
- ✅ The simulation code has no MLflow dependency; MLflow can be replaced without touching it.
- ❌ One more container, and the first third-party Python dependency in the project (the MLflow client).
- ❌ Two copies of each result; the run folder wins if they differ.
