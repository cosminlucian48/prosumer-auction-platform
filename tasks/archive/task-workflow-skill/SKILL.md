---
name: task-workflow
description: Use when picking up, implementing, or checking status on work tracked in tasks/EPIC-*.md and tasks/TASK-*.md (e.g. "what's next", "let's do TASK-11", "implement TASK-10", "update the task board", "show me the dashboard"). Keeps task/epic status fields, tasks/board.json, tasks/README.md, and the published Grid Control dashboard artifact in sync.
---

# Task workflow

This repo tracks dissertation work as `tasks/EPIC-*.md` (large bodies of work) and
`tasks/TASK-*.md` (concrete units of work, each belonging to one epic). Those individual
files are the **only** source of truth. Everything else — `tasks/board.json`, the
generated tables/graph inside `tasks/README.md`, and the published dashboard artifact
**Grid Control** — is derived from them by `tasks/scripts/parse_tasks.py` and must never
be hand-edited.

Dashboard artifact URL: `https://claude.ai/code/artifact/b805e92e-9ec9-44d2-bf51-daa896212b8b`

## Picking up work ("what's next", "let's do TASK-11")

1. Run `python3 tasks/scripts/parse_tasks.py` to make sure `tasks/board.json` reflects
   the current file contents, then read it (or the "Up Next" section it writes into
   `tasks/README.md`).
2. `board.json`'s `"ready"` list is every `Not Started` task whose `depends_on` are all
   `Completed` — that's what "what's next" means here. If the user names a specific task
   that is *not* in `ready`, read that task's `Depends on` line, check the blocking
   task(s)' status, and flag it before starting rather than silently proceeding.
3. Read the full task file (problem, solution, acceptance criteria) and its epic file for
   context before writing code.

## After implementing a task

1. Verify the acceptance criteria in the task file against what was actually built; check
   `[x]` for each satisfied item. Don't check a box that isn't true yet.
2. Update that file's header field to `**Status**: Completed (YYYY-MM-DD)` using today's
   date — keep the existing "Depends on" / "Priority" / "Complexity" fields untouched.
3. If every task under that task's epic is now `Completed`, update the epic file's
   `**Status**` field to `Completed (YYYY-MM-DD)` too (add the field right after the H1 if
   the epic file doesn't have one yet — see EPIC-02 for the expected placement). If only
   some are done, use `In Progress`.
4. Re-run `python3 tasks/scripts/parse_tasks.py`. Read its stdout: it prints any
   `warnings` (e.g. a task depending on a status that doesn't add up, a missing field) —
   surface those to the user, don't silently ignore them.
5. Republish the dashboard so the link stays current: call the Artifact tool on
   `tasks/dashboard.html` with `url` set to the URL above (so it updates in place instead
   of creating a new artifact). Omit `favicon` on this republish — it's already set.

## Adding a new task or epic

Follow the existing header-block convention exactly — the parser reads it with regexes,
not a Markdown parser:

```
# TASK-13: Title Here

**Epic**: [EPIC-04: Auction Engine](EPIC-04-auction-engine.md)
**Priority**: High | Medium | Low
**Complexity**: High | Medium | Low
**Status**: Not Started
**Depends on**: TASK-09, TASK-11   (or "None" / "Nothing (standalone)")
```

Epics use the same `**Status**` / `**Depends on**` fields (depends-on referencing other
`EPIC-xx` ids) but no Priority/Complexity requirement. Add the new file, then run the
parser — it picks up any file matching `tasks/EPIC-*.md` / `tasks/TASK-*.md`
automatically, no registration step needed. Also add a row to the epic's own
"Subtasks" table by hand if the epic file keeps one (that table is descriptive prose, not
parsed).

## Never do this

- Don't hand-edit anything between `<!-- GENERATED:BEGIN -->` and `<!-- GENERATED:END -->`
  in `tasks/README.md`, or `tasks/board.json`, or `tasks/dashboard.html` directly — the
  next parser run overwrites it anyway, so changes made there are silently lost.
- Don't mark a task `Completed` before its acceptance criteria are actually true — the
  dependency-readiness check (`ready` list) trusts `Status` at face value.
