"""Check relative inline links and Markdown heading fragments used by the lab."""

import re
from collections import Counter
from functools import cache
from pathlib import Path
from urllib.parse import unquote, urlsplit

ROOT = Path(__file__).resolve().parents[1]
LINK = re.compile(r"\]\(([^\s()]+(?:\([^()]*\)[^\s()]*)?)\)")
HEADING = re.compile(r"^#{1,6}\s+(.+?)\s*#*\s*$")
FENCE = re.compile(r"^\s*(`{3,}|~{3,})")


@cache
def visible_lines(path):
    fence = None
    lines = []
    for number, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
        match = FENCE.match(line)
        if match:
            marker = match.group(1)
            if fence is None:
                fence = marker
            elif marker.startswith(fence):
                fence = None
        elif fence is None:
            lines.append((number, line))
    return lines


@cache
def heading_ids(path):
    counts = Counter()
    ids = set()
    for _, line in visible_lines(path):
        heading = HEADING.match(line)
        if not heading:
            continue
        text = re.sub(r"\[([^\]]+)\]\([^)]+\)", r"\1", heading.group(1))
        slug = re.sub(r"[^\w\- ]", "", text.lower()).replace(" ", "-")
        count = counts[slug]
        candidate = f"{slug}-{count}" if count else slug
        while candidate in ids:
            count += 1
            candidate = f"{slug}-{count}"
        counts[slug] = count + 1
        ids.add(candidate)
    return ids


def main():
    documents = sorted([*ROOT.glob("*.md"), *ROOT.glob("docs/**/*.md")])
    errors = []
    checked = 0
    for document in documents:
        for number, line in visible_lines(document):
            for link in LINK.finditer(line):
                url = urlsplit(link.group(1))
                if url.scheme or url.netloc:
                    continue
                checked += 1
                target = (document.parent / unquote(url.path)).resolve() if url.path else document
                if not target.is_relative_to(ROOT) or not target.exists():
                    errors.append(f"{document.relative_to(ROOT)}:{number}: missing path {url.path}")
                elif url.fragment and target.suffix.lower() == ".md":
                    if unquote(url.fragment) not in heading_ids(target):
                        errors.append(f"{document.relative_to(ROOT)}:{number}: missing fragment {link.group(1)}")
    for error in errors:
        print(error)
    print(f"Checked {checked} relative links across {len(documents)} Markdown files.")
    return bool(errors)


if __name__ == "__main__":
    raise SystemExit(main())
