"""Check agents, skills and example tasks. Broken files are often ignored without an error."""

import re

import yaml

from spec_model import frontmatter, parse_yaml, policy
from trees import Tree

AGENT = ".github/agents/{name}.agent.md"
HEADINGS = [
    "Mission",
    "Entry check",
    "Input",
    "Steps",
    "Output and where it goes",
    "Never",
    "Exit: impact check, work record, pull request",
]
# 'agent' starts other agents and '*' includes it, so neither is allowed.
# 'request_agent_handoff' only offers a choice that a person has to confirm.
TOOLS = {"read", "search", "edit", "execute", "web", "request_agent_handoff"}
# Tools of other servers, as described in docs/integrations. They only read. A person adds more.
TOOLS |= {
    "jira/getAccessibleAtlassianResources",
    "jira/getJiraIssue",
    "jira/searchJiraIssuesUsingJql",
    "azure-devops/wit_query",
    "azure-devops/wit_work_item",
}
FIELDS = {"name", "description", "tools", "disable-model-invocation", "handoffs"}
HANDOFF_FIELDS = {"label", "agent", "prompt", "send"}
MAX_PROMPT = 30_000
MAX_HANDOFFS = 5


def body_of(text: str) -> str:
    return re.sub(r"\A---\r?\n.*?\r?\n---\r?\n", "", text, count=1, flags=re.DOTALL)


def check_agent(name: str, text: str, agents: set[str], skills: set[str]) -> list[str]:
    meta, body = frontmatter(text), body_of(text)
    problems = []
    if meta.get("name") != name:
        problems.append(f"'name' has to be '{name}', because handovers use it.")
    if not str(meta.get("description") or "").strip():
        problems.append("'description' is missing.")
    if unknown := set(meta) - FIELDS:
        problems.append(f"remove the fields {sorted(unknown)}, or allow them in agent_files.py.")
    if meta.get("disable-model-invocation") is not True:
        problems.append("set 'disable-model-invocation: true', so that no agent can start this one.")
    tools = meta.get("tools")
    if not isinstance(tools, list) or not tools:
        problems.append("list the tools. Without a list, the agent gets all of them.")
    elif forbidden := [tool for tool in tools if tool not in TOOLS]:
        problems.append(f"the tools {forbidden} are not allowed.")
    handoffs = meta.get("handoffs")
    if not isinstance(handoffs, list) or not 1 <= len(handoffs) <= MAX_HANDOFFS:
        problems.append(f"add one to {MAX_HANDOFFS} handoffs.")
        handoffs = []
    for handoff in handoffs:
        if not isinstance(handoff, dict) or set(handoff) != HANDOFF_FIELDS:
            problems.append(f"every handoff needs exactly {sorted(HANDOFF_FIELDS)}.")
            continue
        if handoff["agent"] not in agents - {name}:
            problems.append(f"the handoff '{handoff['label']}' points to the unknown agent '{handoff['agent']}'.")
        if handoff["send"] is not False:
            problems.append(f"the handoff '{handoff['label']}' needs 'send: false'.")
    headings = re.findall(r"^## (.+?)\s*$", body, re.MULTILINE)
    if headings != HEADINGS:
        problems.append(f"the headings have to be exactly: {', '.join(HEADINGS)}.")
    if len(body) > MAX_PROMPT:
        problems.append(f"the prompt has {len(body)} characters, the limit is {MAX_PROMPT}.")
    for skill in re.findall(r"skills? ((?:`[a-z-]+`(?:, | and )?)+)", body):
        for used in re.findall(r"`([a-z-]+)`", skill):
            if used not in skills:
                problems.append(f"the skill '{used}' does not exist.")
    return problems


def check_skill(name: str, text: str) -> list[str]:
    meta = frontmatter(text)
    problems = []
    if meta.get("name") != name or not re.fullmatch(r"[a-z0-9-]{1,64}", name):
        problems.append("'name' has to match the folder: lowercase letters, numbers and hyphens.")
    if not 1 <= len(str(meta.get("description") or "").strip()) <= 1024:
        problems.append("'description' needs 1 to 1024 characters.")
    return problems


def check_tasks(name: str, text: str) -> list[str]:
    data = parse_yaml(text)
    tasks = data.get("tasks") if isinstance(data, dict) else None
    if not isinstance(tasks, list) or not tasks or data.get("agent") != name:
        return [f"needs 'agent: {name}' and at least one task."]
    needed = {"id", "situation", "prompt", "expect", "must_not"}
    return [
        f"task {number} needs {sorted(needed)}, none of them empty."
        for number, task in enumerate(tasks, 1)
        if not isinstance(task, dict) or set(task) != needed or not all(task.values())
    ]


def check(tree: Tree) -> list[str]:
    agents = set(policy("ownership.yml")["agents"])
    skills = {path.split("/")[2] for path in tree.find(".github/skills/*/SKILL.md")}
    problems = []

    def run(path: str, function) -> None:
        if path not in tree.entries:
            problems.append(f"{path} is missing.")
            return
        try:
            problems.extend(f"{path}: {p}" for p in function(tree.text(path)))
        except (UnicodeDecodeError, ValueError, yaml.YAMLError) as error:
            problems.append(f"{path} cannot be read: {error}")

    for name in sorted(agents):
        run(AGENT.format(name=name), lambda text, name=name: check_agent(name, text, agents, skills))
        run(f"factory/evals/{name}.yml", lambda text, name=name: check_tasks(name, text))
    for name in sorted(skills):
        run(f".github/skills/{name}/SKILL.md", lambda text, name=name: check_skill(name, text))

    expected = {AGENT.format(name=name) for name in agents}
    for path in tree.find(".github/agents/**", ".claude/agents/**"):
        if path not in expected:
            problems.append(f"{path} is not one of the twelve agents in factory/ownership.yml. Remove it.")
    return problems
