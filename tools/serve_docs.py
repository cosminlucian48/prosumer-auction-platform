"""Serve the docs as a local site (Python standard library + uv). Run: `mise run docs`.

Copies the repository's Markdown files into .docs-site/pages at the same relative paths, so links such as
../README.md or ../lib/ActressMas/README.md work in the site exactly as on GitHub, then runs Zensical
(settings: zensical.toml) and keeps the copies in sync while it runs. Copies, not symlinks: Zensical
doesn't notice edits behind a symlink. Extra arguments go to `zensical serve`.
"""

import shutil
import subprocess
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PAGES = ROOT / ".docs-site" / "pages"
SKIP = (".claude/", "CLAUDE.md")  # agent configuration, not documentation
ZENSICAL = "zensical@0.1.7"


def sync():
    """Copy new and changed pages; remove copies of pages that no longer exist."""
    # Tracked files plus new ones that aren't git-ignored.
    listed = subprocess.run(
        ["git", "ls-files", "-z", "--cached", "--others", "--exclude-standard", "*.md"],
        cwd=ROOT, check=True, capture_output=True, text=True).stdout
    pages = {p for p in listed.split("\0") if p and not p.startswith(SKIP) and (ROOT / p).is_file()}
    for page in pages:
        source, copy = ROOT / page, PAGES / page
        if not copy.exists() or copy.stat().st_mtime_ns != source.stat().st_mtime_ns:
            copy.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(source, copy)
    for copy in PAGES.rglob("*.md"):
        if copy.relative_to(PAGES).as_posix() not in pages:
            copy.unlink()


def main():
    sync()
    server = subprocess.Popen(["uvx", ZENSICAL, "serve", *sys.argv[1:]], cwd=ROOT)
    try:
        while server.poll() is None:
            time.sleep(1)
            try:
                sync()
            except (OSError, subprocess.CalledProcessError) as error:  # e.g. a file mid-save; retried next second
                print(f"docs sync: {error}", file=sys.stderr)
    except KeyboardInterrupt:
        pass
    finally:
        server.terminate()
        server.wait()


if __name__ == "__main__":
    main()
