"""The gates of the factory. Each gate returns a list of problems. No problem means pass.

Usage: python factory/scripts/gates.py <gate>|all [--base REV] [--head REV] [--author NAME]

Without options, the last commit is compared with the point where its branch left
origin/main. --author names who opened the pull request in Azure DevOps: an agent, human,
or unknown-agent if all agents share one identity. In the pipeline, this script and its policy
come from the base branch, and the pull request is only read as data.
"""

import argparse
import json
import re
import sys
from collections.abc import Callable

import png

import contrast
import status
from spec_model import (
    FEATURE_FILES,
    RECORD_PATH,
    load_adrs,
    load_requirements,
    new_records,
    parse_yaml,
    policy,
    read_record,
    schema_errors,
)
from trees import GitTree, Tree, changes, git, matches

CODE = ["src/**"]
# A new version of a package belongs to no requirement. It still needs a work record.
NOT_CODE = [
    "**/*.md",
    "**/package.json",
    "**/package-lock.json",
    "**/packages.lock.json",
    "**/Directory.Packages.props",
    "**/Dockerfile",
]
TEST_FILES = [
    "src/e2e/**",
    "src/**/*.test.ts",
    "src/**/*.test.tsx",
    "src/**/*Tests.cs",
]
LOCALES = "src/web/src/locales/{language}.json"
MAX_PIXELS = 4_000_000


class Context:
    def __init__(self, base: Tree, head: Tree, tags: set[str] = frozenset(), author: str | None = None):
        self.author = author
        self.base, self.head, self.tags = base, head, set(tags)
        self.changed = changes(base, head)
        self.records = new_records(self.changed)

    def record(self) -> dict | None:
        """The one valid work record of this pull request."""
        if len(self.records) != 1:
            return None
        data, errors = read_record(self.head, self.records[0])
        return None if errors else data


NO_RECORD = "There is no valid work record, so this gate cannot decide. Fix the gate 'work-record' first."


def work_record(ctx: Context) -> list[str]:
    if not ctx.changed:
        return []
    if len(ctx.records) != 1:
        return [
            f"This pull request adds {len(ctx.records)} work records, but it needs exactly one. "
            "Add records/<nnn>-<agent>.yml in the folder of the requirement, or in factory/ "
            "if there is no requirement. People use the agent name 'human'."
        ]
    path = ctx.records[0]
    data, problems = read_record(ctx.head, path)
    if problems:
        return problems
    name = RECORD_PATH.match(path)
    if not name:
        return [f"{path}: the file name has to be <nnn>-<agent>.yml, for example 004-human.yml."]
    if name["agent"] != data["agent"]:
        problems.append(f"{path}: the file name says '{name['agent']}', the content says '{data['agent']}'.")
    if data["requirement"]:
        if not name["folder"].startswith(f"spec/requirements/{data['requirement']}-"):
            problems.append(f"{path}: move the record into the folder of {data['requirement']}.")
    elif name["folder"] != "factory":
        problems.append(f"{path}: a record without a requirement belongs in factory/records/.")
    prefix = f"{name['folder']}/records/{name['number']}-"
    if any(p.startswith(prefix) for p in ctx.base.entries):
        problems.append(f"{path}: the number {name['number']} is already used. Take the next free number.")
    return problems


def wrong_author(author: str | None, agent: str) -> str | None:
    """The record is a claim. The identity that opened the pull request is not."""
    if author is None or author == agent or (author == "unknown-agent" and agent != "human"):
        return None
    if author == "human":
        return (
            f"The record names '{agent}', but a person opened this pull request. "
            "People use the agent name 'human'."
        )
    return f"The record names '{agent}', but '{author}' opened this pull request."


def ownership(ctx: Context) -> list[str]:
    if not ctx.changed:
        return []
    record = ctx.record()
    if record is None:
        return [NO_RECORD]
    agent = record["agent"]
    if problem := wrong_author(ctx.author, agent):
        return [problem]
    if agent == "human":
        return []
    rules = policy("ownership.yml")
    allowed = rules["agents"][agent] + rules["shared"]
    tag_only = rules["pending_tag_only"].get(agent, [])
    return [
        f"{path}: '{agent}' must not change this file. Undo the change and propose the "
        "right agent in the work record. See factory/ownership.yml."
        for path, kind in ctx.changed.items()
        if not (
            path in ctx.records
            or matches(path, allowed)
            or (kind == "M" and matches(path, tag_only))
        )
    ]


def without_pending(text: str) -> list[str]:
    """Lines without the tag @pending. Only real tag lines are touched, never step text."""
    lines = []
    for line in text.splitlines():
        if line.strip().startswith("@"):
            tags = [tag for tag in line.split() if tag != "@pending"]
            if not tags:
                continue
            line = " ".join(tags)
        lines.append(line.rstrip())
    return lines


def pending_count(text: str) -> int:
    tag_lines = [line.split() for line in text.splitlines() if line.strip().startswith("@")]
    return sum(tags.count("@pending") for tags in tag_lines)


def protected_tests(ctx: Context) -> list[str]:
    touched = {p: k for p, k in ctx.changed.items() if k != "A" and matches(p, [FEATURE_FILES])}
    if not touched:
        return []
    record = ctx.record()
    if record is None:
        return [NO_RECORD]
    if record["agent"] == "requirements-engineer":
        return []
    problems = []
    for path, kind in touched.items():
        if kind == "M":
            before, after = ctx.base.text(path), ctx.head.text(path)
            same = without_pending(before) == without_pending(after)
            if same and pending_count(after) <= pending_count(before):
                continue
        problems.append(
            f"{path}: this user test is approved. Only the requirements engineer may change it. "
            "Everybody else may only remove the tag @pending. Undo the change and propose the "
            "requirements engineer in the work record."
        )
    return problems


def traceability(ctx: Context) -> list[str]:
    problems = []
    requirements = load_requirements(ctx.head)
    ids = [item.id for item in requirements]
    problems += [f"{i} is used by more than one requirement." for i in sorted(set(ids)) if ids.count(i) > 1]

    code = [p for p in ctx.changed if matches(p, CODE) and not matches(p, NOT_CODE)]
    if code:
        record = ctx.record()
        approved = {item.id for item in load_requirements(ctx.base)}
        if record is None:
            problems.append(NO_RECORD)
        elif record["requirement"] not in approved:
            problems.append(
                f"{code[0]} and {len(code) - 1} more code files changed, but the work record names no "
                "requirement that is on main. Name one, or propose the requirements engineer."
            )

    tests = "\n".join(
        ctx.head.read(path).decode("utf-8", "replace")
        for path in ctx.head.find(*TEST_FILES)
        if path.endswith((".ts", ".tsx", ".cs"))
    )
    for item in requirements:
        problems += item.problems
        if not item.criteria:
            problems.append(f"{item.folder}: there are no acceptance criteria like '- **{item.id}-AC1** ...'.")
        for criterion in item.criteria:
            if not criterion.startswith(f"{item.id}-"):
                problems.append(f"{item.folder}: {criterion} does not belong to {item.id}.")
            if item.criteria.count(criterion) > 1:
                problems.append(f"{item.folder}: {criterion} is defined more than once.")
        tagged = {c for s in item.scenarios for c in s.criteria}
        for criterion in item.criteria:
            if criterion not in tagged:
                problems.append(f"{item.folder}: {criterion} has no scenario. Tag one with @{criterion}.")
        for criterion in sorted(tagged - set(item.criteria)):
            problems.append(f"{item.folder}: a scenario is tagged @{criterion}, which is not defined.")
        for scenario in item.scenarios:
            if not scenario.criteria:
                problems.append(f"{item.folder}: the scenario '{scenario.name}' names no criterion.")
        for criterion in item.covered:
            if not re.search(rf"{criterion}(?!\d)", tests):
                problems.append(
                    f"{criterion} is marked as built, because its scenario is not @pending, but no test "
                    "in src/ names it. Add the test or keep the tag @pending."
                )

    for path, meta in load_adrs(ctx.head).items():
        problems += [f"{path}: {error}" for error in schema_errors(meta, "adr")]
        linked = meta.get("requirements")
        for requirement in linked if isinstance(linked, list) else []:
            if requirement not in ids:
                problems.append(f"{path}: {requirement} does not exist in spec/requirements/.")
    return list(dict.fromkeys(problems))


def spec_status(ctx: Context) -> list[str]:
    expected = status.render(ctx.head, ctx.tags)
    path = status.STATUS_FILE
    if path in ctx.head.entries and ctx.head.text(path) == expected:
        return []
    return [f"{path} does not match the repository. Run: python factory/scripts/status.py"]


def has_colour(image: bytes) -> bool:
    width, height, rows, info = png.Reader(bytes=image).asRGBA8()
    if width * height > MAX_PIXELS:
        raise ValueError(f"the image has more than {MAX_PIXELS} pixels")
    return any(
        row[0::4] != row[1::4] or row[1::4] != row[2::4] for row in map(bytes, rows)
    )


def mockup(ctx: Context) -> list[str]:
    problems = []
    for path in ctx.head.find("spec/requirements/*/mockups/**"):
        name = path.lower()
        if name.endswith((".jpg", ".jpeg", ".gif", ".webp", ".avif", ".bmp")):
            problems.append(f"{path}: save mockups as PNG, so that this gate can check them.")
        if not name.endswith(".png") or ctx.base.entries.get(path) == ctx.head.entries[path]:
            continue
        try:
            if has_colour(ctx.head.read(path)):
                problems.append(f"{path} contains colour. Mockups use black, white and grey only.")
        except (png.Error, ValueError, EOFError) as error:
            problems.append(f"{path} cannot be read as PNG: {error}")
    return problems


def flatten(data, prefix: str = "") -> dict[str, object]:
    if not isinstance(data, dict):
        return {prefix: data}
    return {k: v for key, value in data.items() for k, v in flatten(value, f"{prefix}.{key}".lstrip(".")).items()}


def languages(ctx: Context) -> list[str]:
    texts, problems = {}, []
    for language in ("en", "de"):
        path = LOCALES.format(language=language)
        if path in ctx.head.entries:
            try:
                texts[language] = flatten(json.loads(ctx.head.text(path)))
            except ValueError as error:
                return [f"{path} is not valid JSON: {error}"]
            problems += [
                f"{path}: '{key}' is empty." for key, value in texts[language].items()
                if not isinstance(value, str) or not value.strip()
            ]
    if not texts:
        return []
    if len(texts) == 1:
        return [f"Only the language '{next(iter(texts))}' exists. Add the other one (en, de)."]
    for here, other in (("en", "de"), ("de", "en")):
        for key in sorted(texts[here].keys() - texts[other].keys()):
            problems.append(f"'{key}' exists in '{here}' but not in '{other}'. Add the translation.")
    return problems


def accessibility(ctx: Context) -> list[str]:
    problems = []
    try:
        problems += contrast.check(json.loads(ctx.head.text("brand/tokens.json")))[1]
    except (KeyError, ValueError, AttributeError, TypeError) as error:
        problems.append(f"brand/tokens.json is missing or broken: {error!r}")
    path = "factory/known-findings.yml"
    if path in ctx.head.entries:
        data = parse_yaml(ctx.head.text(path))
        problems += [f"{path}: {error}" for error in schema_errors(data, "known-findings")]
    return problems


GATES: dict[str, Callable[[Context], list[str]]] = {
    "work-record": work_record,
    "ownership": ownership,
    "protected-tests": protected_tests,
    "traceability": traceability,
    "spec-status": spec_status,
    "mockup": mockup,
    "languages": languages,
    "accessibility": accessibility,
}


def printable(text: str) -> str:
    """Keep pull request content from giving the pipeline a command such as ##vso[...]."""
    return " ".join(text.split()).replace("##", "# #")


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Run the factory gates.")
    parser.add_argument("gate", choices=[*GATES, "all"])
    parser.add_argument("--base", help="default: where the branch left origin/main")
    parser.add_argument("--head", default="HEAD")
    parser.add_argument("--author", help="who opened the pull request, see pr_author.py")
    args = parser.parse_args(argv)
    base = args.base or git("merge-base", "origin/main", args.head).decode().strip()
    ctx = Context(GitTree(base), GitTree(args.head), status.published_tags(), args.author)
    failed = False
    for name in GATES if args.gate == "all" else [args.gate]:
        problems = GATES[name](ctx)
        failed |= bool(problems)
        print(f"{'BLOCKED' if problems else 'PASS   '} {name}")
        for problem in problems:
            print(f"  - {printable(problem)}")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
