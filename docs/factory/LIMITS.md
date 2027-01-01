# What is not enforced

An honest list. These rules are requests, or only partly gates.

| Topic | Limit |
|---|---|
| Ruleset | Checks only block after a person has activated the ruleset. An admin can also change or delete it. |
| Second pair of eyes | This repository is set up for one person, so no approval is required. GitHub does not let people approve their own pull request, and a required approval would block every merge. A person still has to press the merge button, but nothing enforces that they read the change first. |
| Who the agent is | An agent names itself in the work record. It could claim to be somebody else. The damage is limited, because each name opens only its own folders: a developer agent that claims to be the requirements engineer can change a user test, but not code in the same pull request. A reviewer has to notice the wrong name. |
| Tools of an agent | The platform enforces the `tools` list. But `execute` opens a terminal, and a terminal can do almost everything the signed-in person can do. Ten of the twelve agents have it, because they run tests or scripts. |
| The "Never" list | This part of an agent file is text. Only the rules that also appear in [GATES.md](GATES.md) are enforced. |
| Handovers | The Copilot cloud agent ignores `handoffs`. In VS Code, a handover choice does not know whether the pull request is merged, so the next agent is told to check that first. |
| `agent: human` | An agent that claims to be a person escapes the ownership gate. All other gates still apply. |
| Workflow files | The scripts and the policy of the gates come from `main`, but the workflow files come from the pull request itself. A pull request that changes `.github/workflows/` can therefore switch a gate off and still look green. The ownership gate allows this folder only for `devops-engineer` and people. No second person has to approve, so read every change under `.github/` before you merge. |
| Steps without a product | A check skips a step when the file it needs does not exist. If somebody deletes or renames `src/Dockerfile`, `src/web/package.json` or the solution in `src/api/`, the check stays green and tests less. Look at deleted files in a pull request. |
| Backup and rollback | Until `infra/tests/product.sh` is filled in, no value is saved and read like a user does. The log says "NOT TESTED". |
| Names of checks | A new workflow in a pull request could report a check with the name of a gate. The ruleset cannot tell the two apart. Be suspicious of a new workflow you did not ask for. |
| Traceability | The gate sees that a test names a criterion. It cannot see whether the test proves it. |
| Browsers | The user tests run in Chromium only. Nobody has tested Firefox, Safari or a screen reader. |
| Same mistake twice | An agent that writes code and test can misunderstand both in the same way. The user test is written earlier and approved by a person, which reduces the risk. |
| Impact check | The gate sees that there is an answer, not whether it is right. The matrix adds the usual candidates. |
| Mockups | Only PNG files are checked for colour, not their SVG or HTML source. |
| Accessibility | Automated checks find only a part of all problems. They do not prove conformity with WCAG 2.2. |
| Local agents | An agent in an editor works with the rights of the signed-in person. The limits of the Copilot cloud agent do not apply there. Only the ruleset protects `main`. |
| Tools | An agent with write access to another system, such as a ticket system, can change it without a pull request. |
| Status report | The numbers come from a script. The traffic light is a judgement, and no check proves it. The numbers are also only as good as the files in `project/`. |
| Requirements from a ticket | `ticket_check.py` is no gate, because GitHub cannot see the tickets. A person has to run it. |
| Work limit | More than three open agent pull requests or more than 400 changed lines cause a warning, not a block. |

## Why not pull_request_target?

With this event, GitHub would take the workflow file from `main` as well. Since December 2, 2026, GitHub blocks it by default in public repositories, because many workflows used it to run foreign code with too many rights ([source](https://blog.github.com/changelog/2026-11-02-pull_request_target-blocked-by-default-december-2/)). An admin can allow it again with an Actions policy. This repository keeps the safe default and accepts the limit above.
