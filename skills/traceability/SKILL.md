---
name: traceability
description: Keep the link between requirement, decision, code, test and release. Use it when you write code, tests, ADRs or release notes, or when somebody asks why something exists.
---

# Traceability

| Artefact | How it names the requirement |
|---|---|
| Scenario | Tag `@REQ-007-AC1` |
| Automated test | The criterion ID in the test name, for example `REQ-007-AC1 saves a result` |
| ADR | `requirements: [REQ-007]` in the frontmatter |
| Work record | `requirement: REQ-007` |
| Pull request | The ID in the title or the first lines |
| Release note | The ID at the end of the entry |

## Why does this line exist?

1. `git log -L <line>,<line>:<file>` or `git blame` shows the commit.
2. The pull request of that commit names the requirement and contains the work record.
3. The requirement explains who wanted it and why. Its ADRs explain how it was decided.

## Is this requirement done?

Read `spec/STATUS.md`. It is generated: `python factory/scripts/status.py`. Never edit it, and never claim a state that it does not show.

Remove `@pending` only in the pull request that also contains the steps for the scenario and a test that names the criterion.
