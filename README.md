# Software factory in Microsoft Foundry

Twelve agents build a software product, each with one job, from the first wish to the release notes. They are hosted agents in a Microsoft Foundry project and need no GitHub Copilot. The source code of the product is in Azure DevOps. A thirteenth agent, the line manager, runs them one after the other. Between two agents, a person reviews and merges.

This branch is the factory itself: prompts, tools, rules and deployment. You manage it here and publish it to Foundry. You use it in Foundry.

> **State:** the code builds, the tests pass, and both container images start. **Nothing has been deployed to Azure or connected to Azure DevOps yet.** [What is not tested](docs/LIMITS.md#not-tested-yet) has the list. The biggest open question is whether Azure DevOps accepts the identity that Foundry gives an agent. There is a [fallback](docs/SIGN-IN.md).

## Start

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download), Git and the [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli). [SETUP.md](docs/SETUP.md) lists the rights you need.

```bash
git clone --branch software-factory-on-msfoundry --single-branch https://github.com/nicolenders/agents-build-it-you-ship-it.git factory
cd factory
az login --tenant YOUR-TENANT
dotnet run --project src/Factory.Cli -- up
```

The command asks for every part whether it exists already, shows what it is going to do, and waits for your "yes":

| Part | Exists already | Otherwise |
|---|---|---|
| Resource group | You give the name | It is created |
| Foundry resource | You give the name or the resource id. Its settings stay as they are. | It is created |
| Foundry project | Never used. The factory stops if the name is taken. | **Always new** |
| Model deployment | You choose one from a list | It is created, `gpt-5.4-mini` by default |
| Azure DevOps project | You give the name | It is created |
| Repository for the product | Used, and nothing in it is changed | It is created with the starting point from [`template/`](template) |

## Use it

Open your project at <https://ai.azure.com>, choose the agent `line-manager` and open its playground.

| You write | What happens |
|---|---|
| "I want to see which meeting room is free" | The requirements engineer writes REQ-001 and opens a pull request in Azure DevOps |
| "Go on with REQ-001" | The next station starts, but only if you have merged the work of the one before |
| "I have commented on the pull request" | The same agent reads your comments and the failed checks, and continues |
| "Where are we?" | You see every requirement with its stations |

You can also talk to one of the twelve agents directly. In Visual Studio Code, the extension Foundry Toolkit has a [Hosted Agent Playground](https://code.visualstudio.com/docs/intelligentapps/hosted-agents) for the same agents.

## How the agents become a factory

```mermaid
flowchart LR
    P([You]) -- "wish, go on" --> L[Line manager]
    L -- "starts the next station" --> A[Agent in its own sandbox]
    A -- "branch and pull request" --> D[(Azure DevOps)]
    D --> G{Checks<br/>green?}
    G -- no --> A
    G -- yes --> R{You<br/>approve?}
    R -- comment --> A
    R -- merge --> D
    L -. "reads what is merged" .-> D
```

The line manager has no memory of its own. What is merged into `main` is done, and everything else is not. So it does not matter whether you go on after five minutes or after three weeks, in the same chat or in a new one.

The model does not decide about the order. The tool behind "go on" checks [`line.yml`](line.yml) and Azure DevOps, and refuses as long as a pull request is open. With `auto on`, a schedule in Foundry asks the line manager every 15 minutes, and the line moves on by itself after each merge. You still merge.

Foundry has retired its own [workflows](https://learn.microsoft.com/en-us/azure/foundry/agents/concepts/workflow) on December 1, 2026, so this factory does not use them.

| Station | Agent | Job |
|---|---|---|
| 1 | `requirements-engineer` | Turns a wish into a testable requirement |
| 2 | `mockup-designer` | Draws greyscale mockups, so that people talk about the idea |
| 3 | `click-dummy-designer` | Builds clickable HTML in brand colours |
| 4 | `ux-ui-specialist` | Asks: do I know what to do? |
| 5 | `software-architect` | Shows options and records the decision |
| 6 | `backend-developer` | Writes C# and PostgreSQL, with tests |
| 7 | `frontend-developer` | Writes React and TypeScript, with tests |
| 8 | `security-specialist` | Asks: who can read this? |
| 9 | `accessibility-specialist` | Asks: can everybody use it? |
| 10 | `devops-engineer` | Writes pipelines and infrastructure as code |
| 11 | `documentation-writer` | Writes for admins, developers and users |
| On request | `project-lead` | Writes a status report |

Not every requirement needs every station. The requirements engineer proposes a list, and you approve it with the merge.

## What is here

| Path | Content |
|---|---|
| [`agents/`](agents) | The prompts, with the tools each agent has |
| [`skills/`](skills) | Knowledge that several agents need |
| [`line.yml`](line.yml) | The order of the stations |
| [`evals/`](evals/README.md) | Example tasks to test the agents |
| [`src/Factory.Host`](src/Factory.Host) | The program inside the container: one agent with its tools, built with the Microsoft Agent Framework |
| [`src/Factory.Cli`](src/Factory.Cli) | The command that deploys and connects everything |
| [`src/Factory.Core`](src/Factory.Core) | What both share: the line, the ownership rules and the client for Azure DevOps |
| [`infra/`](infra) | Bicep for the resources in Azure |
| [`template/`](template) | The first commit of your product repository, with gates and pipelines |
| [`Dockerfile`](Dockerfile) | The two images |

## Read on

| I want to | Read |
|---|---|
| Set it up, step by step | [SETUP.md](docs/SETUP.md) |
| Change an agent, see logs, know the costs, remove everything | [OPERATION.md](docs/OPERATION.md) |
| Know how agents sign in to Azure DevOps, and what to do if that fails | [SIGN-IN.md](docs/SIGN-IN.md) |
| Know what is not enforced and not tested | [LIMITS.md](docs/LIMITS.md) |

## Licence

[MIT](LICENSE). It covers the factory. You choose the licence of your product.
