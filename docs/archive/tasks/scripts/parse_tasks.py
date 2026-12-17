#!/usr/bin/env python3
"""
Parses tasks/EPIC-*.md and tasks/TASK-*.md into tasks/board.json, then
regenerates the generated tables/graphs in tasks/README.md from that data.

This script is the single source of truth for the task board rollup — never
hand-edit the tables or dependency graph in tasks/README.md; edit the
individual EPIC-*.md / TASK-*.md files and re-run this script instead.

Usage: python3 tasks/scripts/parse_tasks.py
"""
import json
import re
import sys
from datetime import datetime, timezone
from pathlib import Path

TASKS_DIR = Path(__file__).resolve().parent.parent
README_PATH = TASKS_DIR / "README.md"
BOARD_JSON_PATH = TASKS_DIR / "board.json"
DASHBOARD_TEMPLATE_PATH = TASKS_DIR / "scripts" / "dashboard_template.html"
DASHBOARD_PATH = TASKS_DIR / "dashboard.html"

STATUS_ALIASES = {
    "completed": "Completed",
    "in progress": "In Progress",
    "not started": "Not Started",
    "placeholder": "Placeholder",
    "placeholder / not planned": "Placeholder",
}

DATE_RE = re.compile(r"(\d{4}-\d{2}-\d{2})")
ID_RE = re.compile(r"\b((?:TASK|EPIC)-\d+)\b")


def normalize_status(raw: str):
    if not raw:
        return "Unknown", None
    date_match = DATE_RE.search(raw)
    date = date_match.group(1) if date_match else None
    key = raw.split("(")[0].strip().lower()
    status = STATUS_ALIASES.get(key, raw.split("(")[0].strip())
    return status, date


def extract_field(text: str, name: str):
    m = re.search(rf"\*\*{name}\*\*:\s*(.+)", text)
    return m.group(1).strip() if m else None


def parse_title(text: str):
    m = re.search(r"^#\s*((?:TASK|EPIC)-\d+):\s*(.+)$", text, re.MULTILINE)
    if not m:
        return None, None
    return m.group(1), m.group(2).strip()


def extract_ids(text: str):
    if not text:
        return []
    low = text.strip().lower()
    if low.startswith("none") or low.startswith("nothing"):
        return []
    return ID_RE.findall(text)


def parse_task(path: Path, warnings: list):
    text = path.read_text()
    task_id, title = parse_title(text)
    if not task_id:
        warnings.append(f"{path.name}: could not parse title/id")
        return None

    epic_field = extract_field(text, "Epic")
    epic_id = None
    if epic_field:
        m = re.search(r"EPIC-\d+", epic_field)
        epic_id = m.group(0) if m else None
    else:
        warnings.append(f"{task_id}: missing **Epic** field")

    priority = extract_field(text, "Priority") or "Unknown"
    complexity = extract_field(text, "Complexity") or "Unknown"

    status_raw = extract_field(text, "Status")
    if not status_raw:
        warnings.append(f"{task_id}: missing **Status** field")
    status, status_date = normalize_status(status_raw or "")

    depends_raw = extract_field(text, "Depends on")
    depends_on = extract_ids(depends_raw)

    return {
        "id": task_id,
        "title": title,
        "epic": epic_id,
        "priority": priority.split("(")[0].strip(),
        "complexity": complexity,
        "status": status,
        "status_date": status_date,
        "depends_on": depends_on,
        "file": path.name,
    }


def parse_epic(path: Path, warnings: list):
    text = path.read_text()
    epic_id, title = parse_title(text)
    if not epic_id:
        warnings.append(f"{path.name}: could not parse title/id")
        return None

    status_raw = extract_field(text, "Status")
    if not status_raw:
        warnings.append(f"{epic_id}: missing **Status** field")
    status, status_date = normalize_status(status_raw or "")

    priority = extract_field(text, "Priority")
    depends_raw = extract_field(text, "Depends on")
    depends_on = extract_ids(depends_raw)

    return {
        "id": epic_id,
        "title": title,
        "status": status,
        "status_date": status_date,
        "priority": priority.split("(")[0].strip() if priority else "Unknown",
        "depends_on": [d for d in depends_on if d.startswith("EPIC-")],
        "file": path.name,
    }


def build_board():
    warnings = []
    epics = []
    tasks = []

    for path in sorted(TASKS_DIR.glob("EPIC-*.md")):
        epic = parse_epic(path, warnings)
        if epic:
            epics.append(epic)

    for path in sorted(TASKS_DIR.glob("TASK-*.md")):
        task = parse_task(path, warnings)
        if task:
            tasks.append(task)

    epics.sort(key=lambda e: int(e["id"].split("-")[1]))
    tasks.sort(key=lambda t: int(t["id"].split("-")[1]))

    task_status = {t["id"]: t["status"] for t in tasks}
    epic_status = {e["id"]: e["status"] for e in epics}

    for e in epics:
        epic_tasks = [t for t in tasks if t["epic"] == e["id"]]
        if epic_tasks:
            all_done = all(t["status"] == "Completed" for t in epic_tasks)
            any_done = any(t["status"] in ("Completed", "In Progress") for t in epic_tasks)
            derived = "Completed" if all_done else ("In Progress" if any_done else e["status"])
            if e["status"] in ("Completed", "In Progress") and derived != e["status"] and e["status"] != "Placeholder":
                warnings.append(
                    f"{e['id']}: declared status '{e['status']}' but tasks imply '{derived}'"
                )

    for t in tasks:
        for dep in t["depends_on"]:
            if dep not in task_status:
                warnings.append(f"{t['id']}: depends on unknown {dep}")
    for e in epics:
        for dep in e["depends_on"]:
            if dep not in epic_status:
                warnings.append(f"{e['id']}: depends on unknown {dep}")

    ready = []
    for t in tasks:
        if t["status"] != "Not Started":
            continue
        deps = t["depends_on"]
        if all(task_status.get(d) == "Completed" for d in deps):
            ready.append(t["id"])

    return {"epics": epics, "tasks": tasks, "ready": ready, "warnings": warnings}


def render_epics_table(board):
    lines = ["| ID | Title | Status |", "|----|-------|--------|"]
    for e in board["epics"]:
        lines.append(f"| [{e['id']}]({e['file']}) | {e['title']} | {e['status']} |")
    return "\n".join(lines)


def render_tasks_table(board):
    lines = [
        "| ID | Title | Epic | Priority | Complexity | Status |",
        "|----|-------|------|----------|------------|--------|",
    ]
    for t in sorted(board["tasks"], key=lambda t: int(t["id"].split("-")[1])):
        priority = f"**{t['priority']}**" if t["priority"] == "High" else t["priority"]
        lines.append(
            f"| [{t['id']}]({t['file']}) | {t['title']} | {t['epic']} | {priority} | {t['complexity']} | {t['status']} |"
        )
    return "\n".join(lines)


def render_ready_section(board):
    if not board["ready"]:
        return "_Nothing is unblocked right now — every remaining task is waiting on a dependency._"
    by_id = {t["id"]: t for t in board["tasks"]}
    lines = []
    for tid in board["ready"]:
        t = by_id[tid]
        lines.append(f"- **[{t['id']}]({t['file']})** — {t['title']} (epic {t['epic']}, priority {t['priority']})")
    return "\n".join(lines)


def render_mermaid_body(board):
    lines = ["flowchart TD"]
    status_class = {
        "Completed": "done",
        "In Progress": "active",
        "Not Started": "pending",
        "Placeholder": "placeholder",
    }
    for t in board["tasks"]:
        label = f"{t['id']}[\"{t['id']}: {t['title']}\"]"
        lines.append(f"    {label}:::{status_class.get(t['status'], 'pending')}")
    for t in board["tasks"]:
        for dep in t["depends_on"]:
            lines.append(f"    {dep} --> {t['id']}")
    lines += [
        "    classDef done fill:#1a7f37,color:#fff,stroke:#116329;",
        "    classDef active fill:#9a6700,color:#fff,stroke:#7d5700;",
        "    classDef pending fill:#57606a,color:#fff,stroke:#32383f;",
        "    classDef placeholder fill:#8250df,color:#fff,stroke:#6639ba;",
    ]
    return "\n".join(lines)


def render_mermaid(board):
    return "```mermaid\n" + render_mermaid_body(board) + "\n```"


GENERATED_START = "<!-- GENERATED:BEGIN (do not edit — run tasks/scripts/parse_tasks.py) -->"
GENERATED_END = "<!-- GENERATED:END -->"


def render_generated_block(board):
    parts = [
        GENERATED_START,
        "",
        "## Epics",
        "",
        render_epics_table(board),
        "",
        "## Tasks",
        "",
        render_tasks_table(board),
        "",
        "## Up Next (unblocked, Not Started)",
        "",
        render_ready_section(board),
        "",
        "## Dependency Graph",
        "",
        render_mermaid(board),
        "",
        GENERATED_END,
    ]
    return "\n".join(parts)


def update_readme(board):
    if not README_PATH.exists():
        print(f"warning: {README_PATH} does not exist, skipping regeneration", file=sys.stderr)
        return
    text = README_PATH.read_text()
    block = render_generated_block(board)
    if GENERATED_START in text and GENERATED_END in text:
        pattern = re.compile(
            re.escape(GENERATED_START) + r".*?" + re.escape(GENERATED_END), re.DOTALL
        )
        text = pattern.sub(block, text)
    else:
        text = text.rstrip() + "\n\n" + block + "\n"
    README_PATH.write_text(text)


def render_dashboard(board):
    if not DASHBOARD_TEMPLATE_PATH.exists():
        print(f"warning: {DASHBOARD_TEMPLATE_PATH} missing, skipping dashboard", file=sys.stderr)
        return
    template = DASHBOARD_TEMPLATE_PATH.read_text()
    generated_at = datetime.now(timezone.utc).strftime("%Y-%m-%d %H:%M UTC")
    html = template.replace("__BOARD_JSON__", json.dumps(board))
    html = html.replace("__MERMAID__", render_mermaid_body(board))
    html = html.replace("__GENERATED_AT__", generated_at)
    DASHBOARD_PATH.write_text(html)


def main():
    board = build_board()
    BOARD_JSON_PATH.write_text(json.dumps(board, indent=2) + "\n")
    update_readme(board)
    render_dashboard(board)
    print(f"wrote {BOARD_JSON_PATH.relative_to(TASKS_DIR.parent)}")
    print(f"updated {README_PATH.relative_to(TASKS_DIR.parent)}")
    print(f"wrote {DASHBOARD_PATH.relative_to(TASKS_DIR.parent)} (publish this with the Artifact tool)")
    if board["warnings"]:
        print("\nwarnings:")
        for w in board["warnings"]:
            print(f"  - {w}")


if __name__ == "__main__":
    main()
