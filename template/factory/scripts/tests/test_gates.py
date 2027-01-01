"""Every gate has at least one case that passes and one that fails."""

import io
import json
from pathlib import Path

import png
import pytest
import yaml

import gates
import status
from gates import Context
from trees import MemoryTree

REQ = "spec/requirements/REQ-007-record-kpi-result"
REQUIREMENT = """---
id: REQ-007
title: Record a monthly KPI result
topic: Key figures
personal_data:
  processed: false
---

## Acceptance criteria

- **REQ-007-AC1** A lead can save a result.
- **REQ-007-AC2** An invalid result is rejected.
"""
FEATURE = """Feature: Record a monthly KPI result

  @REQ-007-AC1 @pending
  Scenario: Save a result
    Given a lead

  @REQ-007-AC2
  @pending
  Scenario: Reject a result
    Given a lead
"""
ADR = """---
id: ADR-004
title: Data storage
status: accepted
date: 2027-01-10
requirements: [REQ-007]
---
"""
TOKENS = (Path(__file__).parent / "tokens.json").read_text(encoding="utf-8")
BASE = {
    f"{REQ}/requirement.md": REQUIREMENT,
    f"{REQ}/acceptance.feature": FEATURE,
    "docs/adr/004-data-storage.md": ADR,
    "brand/tokens.json": TOKENS,
}


def record(agent="human", requirement="REQ-007", **extra):
    data = {
        "agent": agent,
        "requirement": requirement,
        "summary": "Test",
        "changed": ["a file"],
        "assumptions": [],
        "open_questions": [],
        "impact": [],
        "no_impact_reason": "Only a test",
        "next_step": {"agent": "human", "proposal": "Review"},
    } | extra
    return yaml.safe_dump({k: v for k, v in data.items() if v is not ...})


def context(agent="human", files=None, remove=(), rec=None, base=BASE, tags=(), requirement="REQ-007"):
    """A pull request by one agent with a valid record, unless rec says otherwise."""
    folder = f"{REQ}/records" if requirement else "factory/records"
    head = base | (files or {}) | {f"{folder}/001-{agent}.yml": rec or record(agent, requirement)}
    return Context(MemoryTree(base), MemoryTree({p: c for p, c in head.items() if p not in remove}), tags)


# Work record

def test_work_record_passes():
    assert gates.work_record(context()) == []
    assert gates.work_record(context(requirement=None)) == []


def test_work_record_is_missing():
    ctx = Context(MemoryTree(BASE), MemoryTree(BASE | {"README.md": "x"}))
    assert "adds 0 work records" in gates.work_record(ctx)[0]


@pytest.mark.parametrize("rec, message", [
    (record(no_impact_reason=...), "'no_impact_reason' is a required property"),
    (record(no_impact_reason="  "), "no_impact_reason"),
    (record(agent="project-lead"), "the file name says 'human'"),
    (record(requirement=None), "belongs in factory/records/"),
    (record(requirement="REQ-008"), "move the record into the folder of REQ-008"),
    (record(agent="nobody"), "is not one of"),
    ("a: [", "is not valid YAML"),
    ("just text", "is not of type 'object'"),
])
def test_work_record_is_invalid(rec, message):
    assert message in " ".join(gates.work_record(context(rec=rec)))


def test_work_record_number_is_used():
    base = BASE | {f"{REQ}/records/001-project-lead.yml": record("project-lead")}
    assert "already used" in gates.work_record(context(base=base))[0]


# Ownership

def test_ownership_passes():
    assert gates.ownership(context("backend-developer", {"src/api/A.cs": "x", "spec/STATUS.md": "x"})) == []
    assert gates.ownership(context("human", {"brand/tokens.json": "{}"})) == []


@pytest.mark.parametrize("agent, path", [
    ("backend-developer", "src/web/a.ts"),
    ("backend-developer", "factory/ownership.yml"),
    ("security-specialist", "src/api/A.cs"),
    ("devops-engineer", "AGENTS.md"),
    ("frontend-developer", "spec/requirements/REQ-009-new/acceptance.feature"),
])
def test_ownership_blocks(agent, path):
    problems = gates.ownership(context(agent, {path: "x"}))
    assert len(problems) == 1 and path in problems[0]


@pytest.mark.parametrize(("author", "agent", "problems"), [
    (None, "backend-developer", 0),  # on the computer of a person, nobody knows the author
    ("backend-developer", "backend-developer", 0),
    ("human", "human", 0),
    ("unknown-agent", "backend-developer", 0),
    ("unknown-agent", "human", 1),  # an agent cannot become a person
    ("backend-developer", "human", 1),
    ("backend-developer", "requirements-engineer", 1),
    ("human", "backend-developer", 1),
])
def test_ownership_compares_the_record_with_the_author(author, agent, problems):
    ctx = context(agent, {"spec/STATUS.md": "x"})
    ctx.author = author
    assert len(gates.ownership(ctx)) == problems


def test_ownership_sees_deletions_and_old_records():
    base = BASE | {f"{REQ}/records/000-human.yml": record()}
    ctx = context("backend-developer", base=base, remove=["docs/adr/004-data-storage.md", f"{REQ}/records/000-human.yml"])
    assert len(gates.ownership(ctx)) == 2


def test_every_agent_has_folders():
    agents = json.loads((gates.status.Path(gates.__file__).parents[1] / "schemas/work-record.schema.json").read_text())
    names = set(agents["properties"]["agent"]["enum"]) - {"human"}
    assert set(gates.policy("ownership.yml")["agents"]) == names and len(names) == 12


# Protected tests

ACTIVE = FEATURE.replace(" @pending", "", 1)


@pytest.mark.parametrize("agent, text", [
    ("requirements-engineer", FEATURE.replace("a lead", "a contributor")),
    ("frontend-developer", ACTIVE),
    ("frontend-developer", FEATURE.replace("  @pending\n", "")),
])
def test_protected_tests_pass(agent, text):
    assert gates.protected_tests(context(agent, {f"{REQ}/acceptance.feature": text})) == []


def test_new_user_test_is_not_protected_yet():
    path = "spec/requirements/REQ-008-new/acceptance.feature"
    assert gates.protected_tests(context("human", {path: FEATURE})) == []


@pytest.mark.parametrize("agent, text", [
    ("frontend-developer", ACTIVE.replace("a lead", "anybody")),
    ("frontend-developer", FEATURE.replace("@REQ-007-AC2\n", "@REQ-007-AC1\n")),
    ("human", FEATURE.replace("Save a result", "Save")),
    ("frontend-developer", FEATURE.replace("@REQ-007-AC1 @pending", "@REQ-007-AC1 @pending @pending")),
])
def test_protected_tests_block(agent, text):
    problems = gates.protected_tests(context(agent, {f"{REQ}/acceptance.feature": text}))
    assert "this user test is approved" in problems[0]


def test_protected_tests_block_deletion():
    assert gates.protected_tests(context("human", remove=[f"{REQ}/acceptance.feature"]))


# Traceability

BUILT = {
    f"{REQ}/acceptance.feature": ACTIVE,
    "src/web/result.test.ts": "test('REQ-007-AC1 saves a result')",
}


def test_traceability_passes():
    assert gates.traceability(context()) == []
    assert gates.traceability(context("frontend-developer", BUILT)) == []


def test_code_needs_an_approved_requirement():
    files = {"src/api/A.cs": "x"}
    assert "names no requirement" in gates.traceability(context(files=files, requirement=None))[0]
    # A requirement that arrives in the same pull request is not approved yet.
    assert gates.traceability(context(files=BASE | files, base={"brand/tokens.json": TOKENS}))
    assert gates.traceability(context(files={"src/README.md": "x"}, requirement=None)) == []


def test_a_package_update_needs_no_requirement():
    files = {"src/web/package.json": "{}", "src/web/package-lock.json": "{}", "src/api/Directory.Packages.props": "x"}
    assert gates.traceability(context(files=files, requirement=None)) == []
    assert gates.traceability(context(files=files | {"src/web/src/App.tsx": "x"}, requirement=None))


@pytest.mark.parametrize("files, message", [
    ({f"{REQ}/acceptance.feature": ACTIVE}, "REQ-007-AC1 is marked as built"),
    (BUILT | {"src/web/result.test.ts": "REQ-007-AC10"}, "REQ-007-AC1 is marked as built"),
    ({f"{REQ}/acceptance.feature": FEATURE.replace("@REQ-007-AC2", "@REQ-007-AC9")}, "REQ-007-AC2 has no scenario"),
    ({f"{REQ}/acceptance.feature": FEATURE.replace("@REQ-007-AC1 ", "")}, "names no criterion"),
    ({f"{REQ}/acceptance.feature": "Nonsense"}, "not valid Gherkin"),
    ({f"{REQ}/requirement.md": REQUIREMENT.replace("processed: false", "processed: true")}, "'purpose' is a required"),
    ({f"{REQ}/requirement.md": "no frontmatter"}, "'id' is a required property"),
    ({"docs/adr/004-data-storage.md": ADR.replace("[REQ-007]", "[]")}, "requirements"),
    ({"docs/adr/004-data-storage.md": ADR.replace("REQ-007", "REQ-099")}, "REQ-099 does not exist"),
])
def test_traceability_blocks(files, message):
    assert message in " ".join(gates.traceability(context("human", files)))


# Spec status

def with_status(files, tags=()):
    files = BASE | files
    return Context(MemoryTree({}), MemoryTree(files | {"spec/STATUS.md": status.render(MemoryTree(files), set(tags))}), tags)


def test_spec_status_passes():
    assert gates.spec_status(with_status({})) == []


def test_spec_status_blocks():
    ctx = with_status({})
    ctx.head.files["spec/STATUS.md"] = ctx.head.read("spec/STATUS.md").replace(b"approved", b"released")
    assert "does not match" in gates.spec_status(ctx)[0]
    assert gates.spec_status(context())


@pytest.mark.parametrize("files, tags, expected", [
    ({}, [], "approved"),
    ({f"{REQ}/mockups/form.png": "x"}, [], "designed"),
    (BUILT, [], "approved"),
    ({f"{REQ}/acceptance.feature": FEATURE.replace("@pending", "")}, [], "built"),
    ({f"{REQ}/acceptance.feature": FEATURE.replace("@pending", ""), "docs/releases/1.0.0.en.md": "REQ-007"}, [], "built"),
    ({f"{REQ}/acceptance.feature": FEATURE.replace("@pending", ""), "docs/releases/1.0.0.en.md": "REQ-007"}, ["v1.0.0"], "released"),
])
def test_states_are_derived(files, tags, expected):
    assert f"| {expected} |" in with_status(files, tags).head.text("spec/STATUS.md")


# Mockup

def image(*pixel):
    out = io.BytesIO()
    png.Writer(2, 1, greyscale=False).write(out, [[200, 200, 200, *pixel]])
    return out.getvalue()


def test_mockup_passes():
    assert gates.mockup(context(files={f"{REQ}/mockups/form.png": image(10, 10, 10)})) == []


@pytest.mark.parametrize("name, content, message", [
    ("form.png", image(155, 111, 223), "contains colour"),
    ("form.png", b"text", "cannot be read"),
    ("form.jpg", b"text", "save mockups as PNG"),
])
def test_mockup_blocks(name, content, message):
    assert message in gates.mockup(context(files={f"{REQ}/mockups/{name}": content}))[0]


# Languages

def locales(en, de):
    return {gates.LOCALES.format(language=k): json.dumps(v) for k, v in (("en", en), ("de", de)) if v is not None}


def test_languages_pass():
    assert gates.languages(context()) == []
    assert gates.languages(context(files=locales({"a": {"b": "Save"}}, {"a": {"b": "Speichern"}}))) == []


@pytest.mark.parametrize("en, de, message", [
    ({"a": {"b": "Save", "c": "New"}}, {"a": {"b": "Speichern"}}, "'a.c' exists in 'en' but not in 'de'"),
    ({"a": "Save"}, {"a": " "}, "'a' is empty"),
    ({"a": "Save"}, None, "Add the other one"),
])
def test_languages_block(en, de, message):
    assert message in gates.languages(context(files=locales(en, de)))[0]


# Accessibility

def test_accessibility_passes():
    assert gates.accessibility(context()) == []


@pytest.mark.parametrize("files, message", [
    ({"brand/tokens.json": TOKENS.replace('"action.background": "violet.600"', '"action.background": "violet.500"')}, "3.66:1"),
    ({"brand/tokens.json": "{}"}, "missing or broken"),
    ({"factory/known-findings.yml": "findings: [{id: A1, path: src/web/a.html, rule: x, reason: y}]"}, "does not match"),
])
def test_accessibility_blocks(files, message):
    assert message in gates.accessibility(context(files=files))[0]


def test_output_cannot_start_a_workflow_command():
    assert gates.printable("a\n##vso[task.setvariable variable=x]y") == "a # #vso[task.setvariable variable=x]y"
