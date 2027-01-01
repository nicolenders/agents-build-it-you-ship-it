"""Write the pull request comment: impact proposals and work limit warnings.

The comment informs. It never blocks and never starts an agent.

Usage: python factory/scripts/pr_report.py --base REV --head REV [--open-agent-prs N]
"""

import argparse
import re

from gates import Context
from spec_model import policy
from trees import GitTree, git, matches

MARKER = "<!-- factory-report -->"
URGENCY = {"now": "before the next step", "next": "next", "later": "later"}


def safe(text: str) -> str:
    """Show text from a pull request as plain text: no links, HTML or mentions."""
    flat = " ".join(str(text).split())[:500]
    flat = flat.replace("&", "&amp;").replace("<", "&lt;")
    flat = re.sub(r"([\\`*_\[\]()|~!#])", r"\\\1", flat)
    return flat.replace("@", "@\u200b").replace("://", ":\u200b//")


def matrix_proposals(ctx: Context, author: str) -> dict[str, list[str]]:
    """Agents that the matrix names for the changed paths."""
    found: dict[str, list[str]] = {}
    for rule in policy("impact-matrix.yml")["paths"]:
        if any(matches(path, rule["when"]) for path in ctx.changed):
            for agent, reason in rule["affects"].items():
                if agent != author:
                    found.setdefault(agent, []).append(f"{rule['change']}: {reason}")
    return found


def changed_lines(numstat: bytes) -> int:
    """Added plus deleted lines, without generated and binary files."""
    total = 0
    for entry in numstat.split(b"\0"):
        if entry:
            added, deleted, path = entry.split(b"\t", 2)
            if added != b"-" and not matches(path.decode("utf-8", "replace"), policy("limits.yml")["generated"]):
                total += int(added) + int(deleted)
    return total


def render(ctx: Context, lines_changed: int, open_agent_prs: int | None) -> str:
    record = ctx.record()
    parts = [MARKER, "## Who else needs to know?", ""]
    if record is None:
        parts.append("There is no valid work record, so only the matrix can answer.")
    else:
        for item in record["impact"]:
            parts.append(f"- **{item['agent']}** ({URGENCY[item['urgency']]}): {safe(item['reason'])}")
        if not record["impact"]:
            parts.append(f"The work record says nobody: {safe(record['no_impact_reason'])}")
        step = record["next_step"]
        parts += ["", f"**Proposed next step:** {step['agent']}: {safe(step['proposal'])}"]
        for question in record["open_questions"]:
            parts.append(f"- Open question: {safe(question)}")

    named = {item["agent"] for item in record["impact"]} if record else set()
    author = record["agent"] if record else ""
    missing = {a: r for a, r in matrix_proposals(ctx, author).items() if a not in named}
    if missing:
        parts += ["", "**Not in the work record, but the impact matrix names them:**", ""]
        parts += [f"- **{agent}**: {'; '.join(reasons)}" for agent, reasons in sorted(missing.items())]

    limits = policy("limits.yml")
    warnings = []
    if lines_changed > limits["max_changed_lines"]:
        warnings.append(
            f"{lines_changed} changed lines. More than {limits['max_changed_lines']} are hard to review well."
        )
    if open_agent_prs is not None and open_agent_prs > limits["max_open_agent_pull_requests"]:
        warnings.append(
            f"{open_agent_prs} agent pull requests are open. Review those before you start another agent."
        )
    if warnings:
        parts += ["", "## Work limit", "", *(f"- ⚠️ {warning}" for warning in warnings)]
    parts += ["", "These are proposals. A person decides and starts the next agent.", ""]
    return "\n".join(parts)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--base", required=True)
    parser.add_argument("--head", required=True)
    parser.add_argument("--open-agent-prs", type=int)
    args = parser.parse_args()
    stat = git("diff", "--numstat", "-z", "--no-renames", "--end-of-options", args.base, args.head)
    context = Context(GitTree(args.base), GitTree(args.head))
    print(render(context, changed_lines(stat), args.open_agent_prs))
