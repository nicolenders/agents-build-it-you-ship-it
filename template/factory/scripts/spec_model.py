"""Read requirements, scenarios, decisions and work records from a tree."""

import json
import re
from dataclasses import dataclass, field
from functools import cache
from pathlib import Path

import yaml
from gherkin.errors import CompositeParserException
from gherkin.parser import Parser
from jsonschema import Draft202012Validator

from trees import Tree, matches

# Policy files always come from the folder of this script. In CI that is the base
# branch, so a pull request is measured against the rules that are already approved.
FACTORY = Path(__file__).resolve().parents[1]

REQUIREMENT_FILES = "spec/requirements/*/requirement.md"
FEATURE_FILES = "spec/requirements/*/acceptance.feature"
RECORD_PATTERNS = ["spec/requirements/*/records/*", "factory/records/*"]
ADR_FILES = "docs/adr/[0-9]*.md"

CRITERION = re.compile(r"^\s*[-*]\s+\*\*(REQ-\d{3}-AC\d+)\*\*", re.MULTILINE)
CRITERION_TAG = re.compile(r"^@(REQ-\d{3}-AC\d+)$")
RECORD_PATH = re.compile(r"^(?P<folder>.+)/records/(?P<number>\d{3})-(?P<agent>[a-z-]+)\.yml$")


class _Loader(yaml.SafeLoader):
    """Keeps dates as text, so that schemas can check them."""


_Loader.yaml_implicit_resolvers = {
    key: [entry for entry in entries if entry[0] != "tag:yaml.org,2002:timestamp"]
    for key, entries in yaml.SafeLoader.yaml_implicit_resolvers.items()
}


def parse_yaml(text: str):
    return yaml.load(text, Loader=_Loader)  # noqa: S506  _Loader is a SafeLoader


@cache
def policy(name: str):
    return parse_yaml((FACTORY / name).read_text(encoding="utf-8"))


@cache
def _validator(schema: str) -> Draft202012Validator:
    path = FACTORY / "schemas" / f"{schema}.schema.json"
    return Draft202012Validator(json.loads(path.read_text(encoding="utf-8")))


def schema_errors(data, schema: str) -> list[str]:
    errors = sorted(_validator(schema).iter_errors(data), key=lambda e: list(map(str, e.path)))
    return [f"{'.'.join(map(str, e.path)) or 'file'}: {e.message}" for e in errors]


def frontmatter(text: str) -> dict:
    match = re.match(r"^---\r?\n(.*?)\r?\n---\r?\n", text, re.DOTALL)
    data = parse_yaml(match.group(1)) if match else None
    return data if isinstance(data, dict) else {}


@dataclass
class Scenario:
    name: str
    criteria: list[str]
    pending: bool


@dataclass
class Requirement:
    folder: str
    meta: dict
    criteria: list[str]
    scenarios: list[Scenario] = field(default_factory=list)
    problems: list[str] = field(default_factory=list)

    @property
    def id(self) -> str:
        return str(self.meta.get("id", ""))

    @property
    def covered(self) -> list[str]:
        """Criteria with at least one active scenario."""
        active = {c for s in self.scenarios if not s.pending for c in s.criteria}
        return [c for c in self.criteria if c in active]


def parse_scenarios(text: str) -> list[Scenario]:
    feature = Parser().parse(text).get("feature") or {}
    found = []

    def walk(node: dict, inherited: list[str]) -> None:
        tags = inherited + [tag["name"] for tag in node.get("tags", [])]
        for child in node.get("children", []):
            if "scenario" in child:
                scenario = child["scenario"]
                own = tags + [tag["name"] for tag in scenario["tags"]]
                criteria = [m.group(1) for tag in own if (m := CRITERION_TAG.match(tag))]
                found.append(Scenario(scenario["name"], criteria, "@pending" in own))
            elif "rule" in child:
                walk(child["rule"], tags)

    walk(feature, [])
    return found


def load_requirements(tree: Tree) -> list[Requirement]:
    requirements = []
    for path in tree.find(REQUIREMENT_FILES):
        folder = path.rsplit("/", 1)[0]
        problems = []
        try:
            text = tree.text(path)
            meta = frontmatter(text)
        except (UnicodeDecodeError, ValueError, yaml.YAMLError) as error:
            text, meta = "", {}
            problems.append(f"{path} cannot be read: {error}")
        problems += [f"{path}: {error}" for error in schema_errors(meta, "requirement")]
        item = Requirement(folder, meta, CRITERION.findall(text), problems=problems)
        if not folder.rsplit("/", 1)[1].startswith(f"{item.id}-"):
            problems.append(f"{path}: the folder name has to start with the id '{item.id}-'.")
        feature = f"{folder}/acceptance.feature"
        if feature in tree.entries:
            try:
                item.scenarios = parse_scenarios(tree.text(feature))
            except (UnicodeDecodeError, ValueError, CompositeParserException) as error:
                problems.append(f"{feature} is not valid Gherkin: {error}")
        requirements.append(item)
    return requirements


def load_adrs(tree: Tree) -> dict[str, dict]:
    result = {}
    for path in tree.find(ADR_FILES):
        try:
            result[path] = frontmatter(tree.text(path))
        except (UnicodeDecodeError, ValueError, yaml.YAMLError):
            result[path] = {}
    return result


def new_records(changed: dict[str, str]) -> list[str]:
    return [p for p, kind in changed.items() if kind == "A" and matches(p, RECORD_PATTERNS)]


def read_record(tree: Tree, path: str) -> tuple[dict, list[str]]:
    """Return the record and its problems."""
    try:
        data = parse_yaml(tree.text(path))
    except (UnicodeDecodeError, ValueError, yaml.YAMLError) as error:
        return {}, [f"{path} is not valid YAML: {error}"]
    errors = [f"{path}: {error}" for error in schema_errors(data, "work-record")]
    return (data if isinstance(data, dict) else {}), errors
