# Agents for developers

## Where the parts are

| Part | Where | What belongs there |
|---|---|---|
| Rules for everybody | [`AGENTS.md`](../../AGENTS.md) | Way of working, definition of ready and done, folders |
| One job | `.github/agents/<name>.agent.md` | Mission, entry check, steps, output and limits of one agent |
| Shared knowledge | `.github/skills/<name>/SKILL.md` | How to do something that several agents need, with templates |
| Tests | [`factory/evals/`](../../factory/evals/README.md) | Example tasks with expected properties |

If two agents need the same paragraph, move it into a skill.

## Who starts an agent

Always a person. `disable-model-invocation: true` stops other agents from calling it, and no agent has the tool `agent`. The gate `agent-files` checks both.

## Handovers

Every agent proposes who should act next. Where you see it depends on where the agent runs:

| Place | What you see |
|---|---|
| Work record and pull request | The proposal as text. This always works. |
| VS Code, Copilot sessions | A choice at the end of the chat. When you confirm it, the prompt is sent to the next agent. Needs the setting `chat.agentHost.handoffs.enabled`. |
| VS Code, old local sessions | A button that fills in the prompt. You press send. Microsoft plans to remove this kind of session in February 2027 ([source](https://code.visualstudio.com/docs/agent-customization/custom-agents)). |

The Copilot cloud agent on github.com ignores `handoffs`, so read the proposal in the pull request there.

Each handover prompt tells the next agent to check first that the last pull request is merged. The choice itself does not know that.

## Set a model for one agent

The agents use the model that you choose in the chat. To fix one, add `model` to the frontmatter:

```yaml
model: <name from the model picker>
```

The value has to match a model that your plan and your organisation allow. Names can differ between VS Code and github.com, so check the [GitHub reference](https://docs.github.com/en/copilot/reference/custom-agents-configuration) and the [VS Code reference](https://code.visualstudio.com/docs/agents/reference/custom-agent-file-reference). Add `model` to `FIELDS` in `factory/scripts/agent_files.py` first, otherwise the gate blocks the change. Compare both models with the example tasks before you decide.

## Change an agent

1. Change the file in a branch. Only people change agents and skills.
2. Run `python factory/scripts/gates.py agent-files` on your commit.
3. Run the example tasks of the agent and put the results into the pull request.
4. After the merge, start a new chat, so that the new version is loaded.
