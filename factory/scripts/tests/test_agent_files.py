import pytest

import agent_files
from spec_model import FACTORY
from trees import DiskTree, MemoryTree

ROOT = FACTORY.parent
AGENT = ".github/agents/backend-developer.agent.md"


@pytest.fixture(scope="module")
def files():
    tree = DiskTree(ROOT)
    paths = tree.find(".github/agents/**", ".github/skills/**", "factory/evals/**")
    return {path: tree.text(path) for path in paths}


def test_all_agents_skills_and_tasks_are_valid(files):
    assert agent_files.check(MemoryTree(files)) == []
    assert sum(path.endswith(".agent.md") for path in files) == 12


@pytest.mark.parametrize("path, old, new, message", [
    (AGENT, "- execute\n", "- execute\n- agent\n", "['agent'] are not allowed"),
    (AGENT, "- execute\n", "- '*'\n", "['*'] are not allowed"),
    (AGENT, "- execute\n", "- jira/editJiraIssue\n", "['jira/editJiraIssue'] are not allowed"),
    (AGENT, "- execute\n", "- azure-devops/*\n", "['azure-devops/*'] are not allowed"),
    (AGENT, "disable-model-invocation: true", "disable-model-invocation: false", "no agent can start this one"),
    (AGENT, "name: backend-developer", "name: backend", "'name' has to be"),
    (AGENT, "agent: security-specialist", "agent: nobody", "unknown agent 'nobody'"),
    (AGENT, "send: false", "send: true", "needs 'send: false'"),
    (AGENT, "## Never", "## Please avoid", "the headings have to be exactly"),
    (AGENT, "## Mission\n", "## Mission\n" + "x" * 30_001, "the limit is 30000"),
    (AGENT, "`work-record`", "`work-records`", "'work-records' does not exist"),
    (AGENT, "---\nname", "--\nname", "'description' is missing"),
    (".github/skills/write-adr/SKILL.md", "name: write-adr", "name: Write ADR", "has to match the folder"),
    ("factory/evals/project-lead.yml", "agent: project-lead", "agent: lead", "needs 'agent: project-lead'"),
])
def test_broken_files_are_found(files, path, old, new, message):
    assert old in files[path]
    broken = files | {path: files[path].replace(old, new)}
    assert message in " ".join(agent_files.check(MemoryTree(broken)))


def test_reading_tickets_is_allowed(files):
    changed = files | {AGENT: files[AGENT].replace("- execute\n", "- execute\n- jira/getJiraIssue\n- azure-devops/wit_work_item\n")}
    assert agent_files.check(MemoryTree(changed)) == []


def test_missing_and_extra_agents_are_found(files):
    changed = {path: text for path, text in files.items() if path != AGENT}
    changed[".claude/agents/helper.md"] = "x"
    problems = agent_files.check(MemoryTree(changed))
    assert problems[0] == f"{AGENT} is missing."
    assert ".claude/agents/helper.md is not one of the twelve agents" in problems[-1]
