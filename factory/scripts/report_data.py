"""Collect the data of a status report. The script collects, the project lead assesses.

Usage: python factory/scripts/report_data.py 2027-01-29

Writes reports/status/<date>/data.json. Every number comes with its source. What is not in
the repository is null, and the report shows it as "no data".
"""

import json
import re
import sys
from datetime import date
from pathlib import Path

from spec_model import load_requirements, parse_yaml, schema_errors
from status import published_tags, releases, state
from trees import DiskTree, Tree, git

REPORTS = "reports/status"
PROJECT_FILES = {"plan": None, "risks": "risks", "open-points": "open_points", "decisions-needed": "decisions"}
LEVELS = {"low": 1, "medium": 2, "high": 3}
HIGH_SCORE = 6


def load(tree: Tree, path: str, name: str):
    """Read and check one file. A missing file is no data, a wrong file is an error."""
    if path not in tree.entries:
        return None
    content = parse_yaml(tree.text(path))
    errors = schema_errors({name: content}, "project-data")
    if errors:
        raise ValueError(f"{path}: {errors[0]}")
    return content


def score(risk: dict) -> int | None:
    """Probability times impact, from 1 to 9."""
    if "probability" not in risk or "impact" not in risk:
        return None
    return LEVELS[risk["probability"]] * LEVELS[risk["impact"]]


def still_open(items: list[dict] | None) -> list[dict] | None:
    return None if items is None else [item for item in items if "done" not in item]


def count(items: list[dict] | None) -> int | None:
    return None if items is None else len(items)


def previous_report(tree: Tree, day: str) -> dict | None:
    older = [path for path in tree.find(f"{REPORTS}/*/data.json") if path.split("/")[2] < day]
    return json.loads(tree.text(older[-1])) if older else None


def collect(tree: Tree, tags: set[str], day: str, commit: str) -> dict:
    project = {name: load(tree, f"project/{name}.yml", name) for name in PROJECT_FILES}
    plan = project["plan"]
    risks, points, decisions = (
        still_open((project[name] or {}).get(key)) for name, key in PROJECT_FILES.items() if key
    )
    items = sorted(load_requirements(tree), key=lambda item: item.id)
    requirements = [
        {
            "id": item.id,
            "title": item.meta["title"],
            "topic": item.meta["topic"],
            "state": state(tree, item, releases(tree, item.id, tags)),
        }
        for item in items
    ]
    versions = sorted((t for t in tags if re.fullmatch(r"v\d+\.\d+\.\d+", t)), key=lambda t: [int(n) for n in t[1:].split(".")])
    high = None if risks is None else [risk for risk in risks if (score(risk) or 0) >= HIGH_SCORE]
    overdue = None if points is None else [point for point in points if point.get("due", day) < day]

    figures = {
        "built": (sum(r["state"] in ("built", "released") for r in requirements), len(requirements), "spec/STATUS.md"),
        "criteria": (sum(len(i.covered) for i in items), sum(len(i.criteria) for i in items), "acceptance.feature"),
        "released": (sum(r["state"] == "released" for r in requirements), len(requirements), "Git tags"),
        "high_risks": (count(high), None, "project/risks.yml"),
        "open_points": (count(points), None, "project/open-points.yml"),
        "overdue": (count(overdue), None, "project/open-points.yml"),
    }
    before = previous_report(tree, day)
    return {
        "date": day,
        "commit": commit,
        "previous": before and before["date"],
        "version": versions[-1] if versions else None,
        "figures": {
            name: {
                "value": value,
                "total": total,
                "previous": before and before["figures"].get(name, {}).get("value"),
                "previous_total": before and before["figures"].get(name, {}).get("total"),
                "source": source,
            }
            for name, (value, total, source) in figures.items()
        },
        "requirements": requirements,
        "plan": plan,
        "risks": risks,
        "open_points": points,
        "decisions": decisions,
        "example_data": any((content or {}).get("origin") for content in project.values()),
    }


def main(arguments: list[str]) -> int:
    try:
        day = date.fromisoformat(arguments[0]).isoformat()
    except (IndexError, ValueError):
        print("Name the date of the report, such as 2027-01-29.", file=sys.stderr)
        return 1
    root = Path(git("rev-parse", "--show-toplevel").decode().strip())
    commit = git("rev-parse", "--short=7", "HEAD", cwd=root).decode().strip()
    folder = root / REPORTS / day
    try:
        data = collect(DiskTree(root), published_tags(root), day, commit)
    except ValueError as error:
        print(error, file=sys.stderr)
        return 1
    folder.mkdir(parents=True, exist_ok=True)
    (folder / "data.json").write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8", newline="\n")
    print(f"Wrote {REPORTS}/{day}/data.json")
    print(f"Next: write {REPORTS}/{day}/assessment.yml, then run python factory/scripts/report.py {day}")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
