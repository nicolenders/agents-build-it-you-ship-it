"""Report where requirements and their tickets differ. Nothing is changed on either side.

Usage: python factory/scripts/ticket_check.py tickets.csv

The CSV file is an export from Jira or Azure DevOps. Only requirements with a "ticket" in their
frontmatter are compared. Exit code 1 means that something differs or is missing.
"""

import csv
import io
import re
import sys
from html import unescape
from pathlib import Path

from spec_model import load_requirements
from trees import DiskTree, Tree, git

# The first column that exists is used. Jira first, then Azure DevOps.
KEY_COLUMNS = ["Issue key", "ID"]
TITLE_COLUMNS = ["Summary", "Title"]
CRITERIA_COLUMNS = ["Acceptance Criteria", "Custom field (Acceptance Criteria)", "Description"]
CRITERION = re.compile(r"^\s*[-*]\s+\*\*(REQ-\d{3}-AC\d+)\*\*\s*(.+(?:\n[ \t]+\S.*)*)", re.MULTILINE)


def plain(text: str) -> str:
    """Words only, so that HTML, Markdown and line breaks do not count as a difference."""
    return " ".join(re.findall(r"\w+", unescape(re.sub(r"<[^>]+>", " ", text)).lower()))


def read_tickets(text: str) -> dict[str, dict[str, str]]:
    rows = list(csv.DictReader(io.StringIO(text.lstrip("\ufeff"))))
    columns = rows[0].keys() if rows else []
    key = next((name for name in KEY_COLUMNS if name in columns), None)
    title = next((name for name in TITLE_COLUMNS if name in columns), None)
    if not key or not title:
        raise ValueError(f"The file needs a column {' or '.join(KEY_COLUMNS)} and a column {' or '.join(TITLE_COLUMNS)}.")
    criteria = [name for name in CRITERIA_COLUMNS if name in columns]
    if not criteria:
        raise ValueError(f"The file needs at least one of these columns: {', '.join(CRITERIA_COLUMNS)}.")
    return {row[key]: {"title": row[title] or "", "criteria": " ".join(row[name] or "" for name in criteria)} for row in rows}


def differences(tree: Tree, tickets: dict[str, dict[str, str]]) -> tuple[int, list[str]]:
    """Return the number of compared requirements and one line per difference."""
    compared, found = 0, []
    for item in sorted(load_requirements(tree), key=lambda i: i.id):
        link = item.meta.get("ticket")
        if not link:
            continue
        compared += 1
        ticket = tickets.get(link["key"])
        name = f"{item.id} and {link['key']}"
        if ticket is None:
            found.append(f"{name}: the ticket is not in the file")
            continue
        if plain(item.meta["title"]) != plain(ticket["title"]):
            found.append(f'{name}: the title is "{item.meta["title"]}" here and "{ticket["title"]}" in the ticket')
        words = plain(ticket["criteria"])
        for criterion, text in CRITERION.findall(tree.text(f"{item.folder}/requirement.md")):
            if plain(text) not in words:
                found.append(f"{name}: the text of {criterion} is not in the ticket")
    return compared, found


def main(arguments: list[str]) -> int:
    if len(arguments) != 1:
        print("Name one CSV file with exported tickets.", file=sys.stderr)
        return 2
    root = Path(git("rev-parse", "--show-toplevel").decode().strip())
    try:
        tickets = read_tickets(Path(arguments[0]).read_text(encoding="utf-8"))
    except (OSError, ValueError) as error:
        print(error, file=sys.stderr)
        return 2
    compared, found = differences(DiskTree(root), tickets)
    print("\n".join(found) or f"Compared {compared} requirements with a ticket, no differences.")
    return 1 if found else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
