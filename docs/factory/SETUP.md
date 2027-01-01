# Setup by hand

These steps need a person with admin rights. No script or agent does them for you. The steps for Copilot itself follow with the agents in phase 3.

## 1. Find a second reviewer

GitHub does not let people approve their own pull request. It also does not let the person who asked the Copilot cloud agent for a pull request approve it ([source](https://docs.github.com/en/copilot/concepts/agents/cloud-agent/risks-and-mitigations)). A required approval therefore needs a second account.

1. Invite the second account with write access.
2. Add it to every line in [`.github/CODEOWNERS`](../../.github/CODEOWNERS). Otherwise pull requests by the first code owner can never be merged.

**Working alone?** Use the option `--solo` in step 3. All checks still block, but nobody has to approve. You lose the protection against your own mistakes. This is a visible setting in the ruleset, not a bypass.

## 2. Check that the gates run

Open a pull request and wait until all checks have run once. The workflow for the gates only starts for pull requests that are opened or updated after it is on `main`.

## 3. Protect main

```bash
factory/setup/create-ruleset.sh OWNER/REPO
```

The script shows the ruleset and asks before it creates it. It uses [`ruleset.json`](../../factory/setup/ruleset.json):

| Setting | Value |
|---|---|
| Pull request required | yes, with one approval |
| Code owner review | required |
| Approval after the last push | required, old approvals are dismissed |
| Open review threads | have to be resolved |
| Required checks | `build and test`, `security` and the eight `gate / ...` checks, accepted only from GitHub Actions (app 15368) |
| Branch up to date with `main` | required |
| Force push and deletion | blocked |
| Bypass | nobody |

To do it in the browser instead, open **Settings > Rules > Rulesets > New ruleset > Import a ruleset** and choose the file.

## 4. Prove it

Open a pull request that breaks a rule, for example one of those in [GATES.md](GATES.md), and check that the merge button is blocked.
