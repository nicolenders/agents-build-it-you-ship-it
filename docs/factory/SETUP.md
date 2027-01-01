# Setup by hand

These steps need a person with admin rights. No script or agent does them for you.

## What only you can do

| Step | Needed for | Where |
|---|---|---|
| Turn on GitHub Copilot, and the cloud agent if you want it | Running an agent | [Step 1](#1-turn-on-github-copilot) |
| Try the agents with their [example tasks](../../factory/evals/README.md) | Knowing that they work | Nobody has done this yet, also not in the repository this template comes from |
| Activate the ruleset | Gates that really block | [Step 3](#3-protect-main) |
| Turn on Dependabot alerts, secret scanning and push protection | Supply chain | [Step 4](#4-turn-on-the-security-features) |
| Merge or close the pull requests of Dependabot, after adding a work record | Current packages | [Step 4](#4-turn-on-the-security-features) |
| Create `project/plan.yml` and `risks.yml` | A complete status report | [`project/`](../../project/README.md) |
| Publish a version | The state "released", and an image to go back to | [Step 5](#5-publish-a-version) |
| Answer the questions on data protection and the works council | Using it with real people | [`constraints.md`](../../spec/constraints.md) |
| Choose region and budget, and create the resource group | A deployment to Azure | [`infra/`](../../infra/README.md#before-you-deploy) |
| Connect Jira or Azure DevOps | Requirements from tickets | [Integrations](../integrations/README.md) |

For the first feature, the first three are enough. The rest can wait. If you have not started your project yet, begin with [START.md](START.md).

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
