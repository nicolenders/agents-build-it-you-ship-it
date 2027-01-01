# Setup by hand

These steps need a person with admin rights. No script or agent does them for you.

## 1. Turn on GitHub Copilot

| Where you run agents | What you need |
|---|---|
| VS Code | A Copilot plan, and this repository opened as a folder. The agents appear in the agent picker. |
| github.com | A Copilot plan that includes the cloud agent, and the cloud agent enabled for this repository. Organisations may have to allow it in their Copilot policies. |

The agent files have to be on the default branch to be available on github.com ([source](https://docs.github.com/en/copilot/reference/custom-agents-configuration)).

**Handover choices in VS Code:** set `chat.agentHost.handoffs.enabled` to `true` in your user settings and start a new chat. The setting is off by default ([source](https://code.visualstudio.com/docs/agent-customization/custom-agents)). Without it, read the proposal in the pull request and choose the next agent yourself. [Agents for developers](../developer/agents.md) explains what happens when you choose a handover.

**Workflows of the cloud agent:** leave the default, so that a person has to press **Approve and run workflows** on its pull requests ([source](https://docs.github.com/en/copilot/concepts/agents/cloud-agent/risks-and-mitigations)).

## 2. Check that the gates run

Open a pull request and wait until all checks have run once. The scripts of the gates come from `main`, so a new gate works only after the change that adds it is merged.

## 3. Protect main

```bash
factory/setup/create-ruleset.sh OWNER/REPO
```

The script shows the ruleset and asks before it creates it. It uses [`ruleset.json`](../../factory/setup/ruleset.json), which is made for one person who works alone:

| Setting | Value |
|---|---|
| Pull request required | yes, without a required approval |
| Required checks | `build and test`, `user tests`, `backup and rollback`, `infrastructure`, `security` and the nine `gate / ...` checks, accepted only from GitHub Actions (app 15368) |
| Branch up to date with `main` | required |
| Open review threads | have to be resolved |
| Force push and deletion | blocked |
| Bypass | nobody |

You can merge your own pull requests and those of the cloud agent, as soon as all checks are green. What you give up is the second pair of eyes, see [LIMITS.md](LIMITS.md).

To do it in the browser instead, open **Settings > Rules > Rulesets > New ruleset > Import a ruleset** and choose the file.

### With a second reviewer

GitHub does not let people approve their own pull request, nor one that they asked the cloud agent for. A required approval therefore needs a second account:

1. Invite the second account with write access.
2. Add it to every line in [`.github/CODEOWNERS`](../../.github/CODEOWNERS).
3. Create the ruleset with `factory/setup/create-ruleset.sh OWNER/REPO --second-reviewer`. It requires one approval, a code owner review and an approval after the last push.

## 4. Turn on the security features

Open **Settings > Advanced Security**. Private repositories need a GitHub Team or Enterprise plan and a paid product for some of them ([source](https://docs.github.com/en/get-started/learning-about-github/about-github-advanced-security)).

| Feature | Recommendation | What a private repository needs |
|---|---|---|
| Dependabot alerts and security updates | on | nothing extra |
| Secret scanning and push protection | on | GitHub Secret Protection |
| Code scanning with CodeQL | optional, not part of this factory | GitHub Code Security |

[`dependabot.yml`](../../.github/dependabot.yml) also proposes new versions once a month. These pull requests come without a work record, so the gate `work-record` stays red. Add a record with `agent: human` and `requirement: null` to the branch, then merge. Delete the file if you do not want these updates.

## 5. Publish a version

[`docs/releases/README.md`](../releases/README.md#publish) describes the steps. After the first release, open the package on your profile page, and check under **Package settings** that it is public if others should be able to use the image.

## 6. Prove it

Open a pull request that breaks a rule, for example one of those in [GATES.md](GATES.md), and check that the merge button is blocked.
