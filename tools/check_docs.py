"""Documentation checks (Python standard library only). Run: `mise run docs-check`.

1. Internal Markdown links resolve: the target file exists and, for `#anchor` links, the target has a
   heading with that GitHub-style anchor.
2. Every ADR in docs/adr/ (except the template) has a row in docs/adr/overview.md.
3. Every page under docs/ (except index.md and archive/) is linked from docs/index.md and is in the
   local site's navigation (`nav` in zensical.toml).
4. Lists have a blank line before them and nest by 4 spaces. GitHub is more lenient, but the local
   site (`mise run docs`) would show them as running text.

docs/archive/ is history and isn't checked. Exit code 1 if anything fails.
"""

import re
import sys
import tomllib
from pathlib import Path
from urllib.parse import unquote

ROOT = Path(__file__).resolve().parent.parent
DOCS = ROOT / "docs"
SKIP_DIRS = {".git", "bin", "obj", "node_modules", "actress-mas-docs", ".claude", ".docs-site"}
ARCHIVE = DOCS / "archive"
SITE_FORMAT_EXEMPT = {"data", "lib"}  # source data and vendored code aren't reformatted for the site

LINK = re.compile(r"(?<!!)\[[^\]]*\]\(([^)\s]+)(?:\s+\"[^\"]*\")?\)")
FENCE = re.compile(r"^(```|~~~).*?^\1", re.S | re.M)
INLINE_CODE = re.compile(r"`[^`\n]*`")
LIST_ITEM = re.compile(r"^( *)(?:[-*+]|\d+[.)]) ")
HEADING = re.compile(r"^(#{1,6})\s+(.+?)\s*#*\s*$", re.M)


def markdown_files():
    for path in sorted(ROOT.rglob("*.md")):
        rel = path.relative_to(ROOT)
        if any(part in SKIP_DIRS for part in rel.parts):
            continue
        if ARCHIVE in path.parents:
            continue
        yield path


def strip_code(text):
    return INLINE_CODE.sub("", FENCE.sub("", text))


def slug(heading):
    """GitHub's heading anchor: lowercase, drop punctuation except - and _, spaces to hyphens."""
    text = re.sub(r"<[^>]+>", "", heading)
    text = re.sub(r"\[([^\]]*)\]\([^)]*\)", r"\1", text)  # links -> their text
    text = text.replace("`", "").strip().lower()
    text = "".join(ch for ch in text if ch.isalnum() or ch in " -_")
    return text.replace(" ", "-")


def anchors(path, cache={}):
    if path not in cache:
        found, counts = set(), {}
        for _, title in HEADING.findall(FENCE.sub("", path.read_text(encoding="utf-8"))):
            base = slug(title)
            n = counts.get(base, 0)
            found.add(base if n == 0 else f"{base}-{n}")
            counts[base] = n + 1
        cache[path] = found
    return cache[path]


def links(path):
    for target in LINK.findall(strip_code(path.read_text(encoding="utf-8"))):
        target = target.strip("<>")
        if re.match(r"^[a-z][a-z0-9+.-]*:", target, re.I):  # http:, https:, mailto:, ...
            continue
        yield target


def resolve(source, target):
    file_part, _, anchor = target.partition("#")
    dest = (source.parent / unquote(file_part)).resolve() if file_part else source.resolve()
    return dest, anchor


def list_problems(path):
    in_fence, previous = False, ""
    for number, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
        item = LIST_ITEM.match(line)
        if re.match(r"\s*(```|~~~)", line):
            in_fence = not in_fence
        elif item and not in_fence:
            if previous.strip() and previous[0] not in " #" and not LIST_ITEM.match(previous):
                yield number, "list needs a blank line before it"
            if len(item[1]) % 4:
                yield number, "nested list needs 4 spaces per level"
        previous = line


def nav_pages(entry):
    if isinstance(entry, str):
        yield entry
    else:
        for child in entry.values() if isinstance(entry, dict) else entry:
            yield from nav_pages(child)


def main():
    errors = []

    for md in markdown_files():
        for target in links(md):
            dest, anchor = resolve(md, target)
            rel = md.relative_to(ROOT)
            if not dest.exists():
                errors.append(f"{rel}: broken link -> {target}")
            elif anchor and dest.suffix == ".md" and anchor not in anchors(dest):
                errors.append(f"{rel}: missing anchor #{anchor} in {dest.relative_to(ROOT)}")
        if md.relative_to(ROOT).parts[0] in SITE_FORMAT_EXEMPT:
            continue
        for number, problem in list_problems(md):
            errors.append(f"{md.relative_to(ROOT)}:{number}: {problem}")

    overview = DOCS / "adr" / "overview.md"
    listed = {resolve(overview, t)[0] for t in links(overview)}
    for adr in sorted((DOCS / "adr").glob("ADR-*.md")):
        if adr.name != "ADR-000-template.md" and adr.resolve() not in listed:
            errors.append(f"docs/adr/overview.md: {adr.name} is not listed")

    index = DOCS / "index.md"
    indexed = {resolve(index, t)[0] for t in links(index)}
    site = tomllib.loads((ROOT / "zensical.toml").read_text(encoding="utf-8"))
    nav = {(ROOT / page).resolve() for page in nav_pages(site["project"]["nav"])}
    for page in sorted(nav):
        if not page.exists():
            errors.append(f"zensical.toml: nav page {page.relative_to(ROOT)} doesn't exist")
    for page in sorted(DOCS.rglob("*.md")):
        if page == index or ARCHIVE in page.parents:
            continue
        if page.resolve() not in indexed:
            errors.append(f"docs/index.md: {page.relative_to(ROOT)} is not linked")
        if page.resolve() not in nav:
            errors.append(f"zensical.toml: {page.relative_to(ROOT)} is not in nav")

    for error in errors:
        print(error)
    print(f"docs-check: {'FAILED, ' + str(len(errors)) + ' problem(s)' if errors else 'OK'}")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
