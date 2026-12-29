# /// script
# requires-python = ">=3.12"
# dependencies = ["mlflow-skinny==3.18.2"]  # same version as the server in docker-compose.yml
# ///
"""Log run folders to MLflow. Run: `mise run log-run [folder ...]` (default: the newest folder in runs/).

Experiment = the run's scenario, run name = its name. Numbers in metrics.json become metrics, the
community's per-tick values become `tick/...` metrics with the tick as step (for charts), and all files
are attached. A logged folder gets an mlflow.json, so it isn't logged twice; delete that file to log it
again. Design: docs/adr/ADR-008-mlflow-for-results.md, docs/features/results.md.
"""

import csv
import json
import os
import sys
import time
import urllib.request
from datetime import datetime
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
RUNS = ROOT / "runs"
URL = os.environ.get("MLFLOW_TRACKING_URI") or "http://localhost:5050"
MARKER = "mlflow.json"
BATCH = 1000  # MLflow's limit of metrics per request

# Both are read when mlflow is imported: no usage data sent out, no advice for coding agents in the output.
os.environ["MLFLOW_DISABLE_TELEMETRY"] = "true"
os.environ["MLFLOW_DISABLE_AGENT_HINT"] = "1"


def newest_folder():
    folders = sorted(p.parent for p in RUNS.glob("*/run.json"))
    if not folders:
        sys.exit("log-run: no run folder in runs/; create one with `mise run run`")
    return folders[-1]


def check_server():
    """Fail fast with a useful message; MLflow's own client retries for minutes."""
    try:
        urllib.request.urlopen(f"{URL}/health", timeout=3).close()
    except OSError as error:
        sys.exit(f"log-run: MLflow isn't reachable at {URL} ({error}).\n"
                 "The run folder is safe. Start the server with `mise run mlflow`, then `mise run log-run`.")


def log(folder, client):
    from mlflow.entities import Metric, Param, RunTag

    run = json.loads((folder / "run.json").read_text(encoding="utf-8"))
    values = json.loads((folder / "metrics.json").read_text(encoding="utf-8"))
    started = int(datetime.fromisoformat(run["started_at"]).timestamp() * 1000)

    experiment = client.get_experiment_by_name(run["scenario"])
    experiment_id = experiment.experiment_id if experiment else client.create_experiment(run["scenario"])
    run_id = client.create_run(experiment_id, start_time=started, run_name=run["name"]).info.run_id
    try:
        metrics = [Metric(k, v, started, 0) for k, v in values.items() if isinstance(v, (int, float))]
        with open(folder / "community_ticks.csv", encoding="utf-8", newline="") as file:
            for row in csv.DictReader(file):
                tick = int(row.pop("tick"))
                row.pop("time")
                metrics += [Metric(f"tick/{k}", float(v), started, tick) for k, v in row.items()]

        params = [Param(k, str(run[k])) for k in ("mechanism", "price_day", "price_date", "households", "cable_limit_kw", "overload_eur_per_kwh", "days", "git_commit")]
        tags = [RunTag(k, v) for k, v in values.items() if isinstance(v, str)]
        tags += [RunTag("run_folder", folder.name), RunTag("uncommitted_changes", str(run["uncommitted_changes"])),
                 RunTag("complete", str(run["complete_ticks"] == run["ticks"]))]

        if "based_on" in run:  # the optimum names the baseline it was computed from
            tags.append(RunTag("based_on", run["based_on"]))

        client.log_batch(run_id, params=params, tags=tags)
        for start in range(0, len(metrics), BATCH):
            client.log_batch(run_id, metrics=metrics[start:start + BATCH])
        for file in sorted(folder.iterdir()):
            client.log_artifact(run_id, str(file))
    except BaseException:
        client.set_terminated(run_id, "FAILED")
        raise
    client.set_terminated(run_id, "FINISHED", end_time=int(time.time() * 1000))

    link = f"{URL}/#/experiments/{experiment_id}/runs/{run_id}"
    (folder / MARKER).write_text(json.dumps({"run_id": run_id, "url": link}, indent=2) + "\n", encoding="utf-8")
    print(f"log-run: {folder.name} -> {link}")


def main():
    folders = [Path(a).resolve() for a in sys.argv[1:]] or [newest_folder()]
    for folder in folders:
        if not (folder / "run.json").exists():
            sys.exit(f"log-run: {folder} is not a finished run folder (no run.json)")
    check_server()

    from mlflow import MlflowClient
    client = MlflowClient(tracking_uri=URL)
    for folder in folders:
        if (folder / MARKER).exists():
            print(f"log-run: {folder.name} is already in MLflow; skipped")
        else:
            log(folder, client)


if __name__ == "__main__":
    main()
