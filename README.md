# Software factory: template for a new project

This is a small software factory without a product. Twelve GitHub Copilot agents each do one job, from the first wish to the release notes. Every agent ends its work with a pull request, and a person decides whether it goes on. You bring the idea for the product.

> **An instruction is a request, a gate is a decision.**
> "Please do not change the tests" is a request. A check that blocks the merge is a gate. If a rule matters here, it becomes a gate. If it cannot be enforced, the documentation says so.


## Start

You need Git and Python 3.13. Create an empty repository on GitHub, then:

```bash
git clone --branch software-factory-template --single-branch --no-tags https://github.com/nicolenders/agents-build-it-you-ship-it.git my-product
cd my-product
git remote remove origin
git checkout --orphan main
git branch -D software-factory-template

python factory/setup/new_project.py --name "My Product" --repo OWNER/REPO

git add --all
git commit -m "Start from the software factory template"
git remote add origin https://github.com/OWNER/REPO.git
git push -u origin main
```

The script replaces this page with a README for your product. [`START.md`](docs/factory/START.md) explains each step and goes on to the first requirement.

## What is a software factory?

In a workshop, one person works with one clever tool. That is fine for small things, but later nobody can say how the result was made.

A factory has stations, handovers, checks and a record. One small feature goes down the line, then the next one. The agents do not get smarter that way. They get one direction: the same specification, the same rules and the same way out.

```mermaid
flowchart LR
    W([Wish]) --> R[Requirements<br/>and user tests]
    R --> D[Mockup and<br/>click dummy]
    D --> A[Architecture<br/>decision]
    A --> B[Code<br/>and tests]
    B --> S[Security, UX and<br/>accessibility review]
    S --> L[Delivery and<br/>documentation]
    L --> V([Release])
```

Between all stations, the line stops:

```mermaid
flowchart LR
    Agent[Agent works<br/>in a branch] --> PR[Pull request]
    PR --> Checks{Checks<br/>pass?}
    Checks -- no --> Agent
    Checks -- yes --> Person{Person<br/>decides}
    Person -- sends it back --> Agent
    Person -- merges --> Next[Person starts<br/>the next agent]
```

Merging is the approval. What is on `main` is approved, and what is not on `main` does not exist for the next agent. No agent starts another agent.

## What is in the template?

| Part | What it does | Where | State |
|---|---|---|---|
| Agents | Twelve job descriptions as text files | [`.github/agents/`](.github/agents), [guide](docs/developer/agents.md) | Ready |
| Shared rules | Way of working, definition of ready and done, folder ownership | [`AGENTS.md`](AGENTS.md) | Ready |
| Skills | Knowledge that several agents need | [`.github/skills/`](.github/skills) | Ready |
| Gates | Checks that block a merge when a rule is broken | [`GATES.md`](docs/factory/GATES.md), [`factory/`](factory/README.md) | Ready, also without a product |
| Issue forms | Wish, defect and task for an agent | [`.github/ISSUE_TEMPLATE/`](.github/ISSUE_TEMPLATE) | Ready |
| User test harness | Runs the scenarios of the specification in a browser | [`src/e2e/`](src/README.md#user-tests) | Ready |
| Status report | Five pages for your slides, built from the repository | [`reports/`](reports/README.md) | Ready |
| Release workflow | Release notes in two languages, container image and software bill of materials | [`docs/releases/`](docs/releases/README.md) | Ready, needs a product |
| Infrastructure | Bicep for Azure Container Apps and PostgreSQL | [`infra/`](infra/README.md) | A starting point, never deployed |
| Integrations | How an agent reads tickets from Jira or Azure DevOps | [`docs/integrations/`](docs/integrations/README.md) | Guides, nothing is connected |
| Brand | Colours, type and shape as data, with tested contrast | [`brand/`](brand/README.md) | Placeholder, put in yours |
| Specification | Requirements, acceptance criteria and user tests | [`spec/`](spec/README.md) | Empty |
| Product | The application that the factory builds | [`src/`](src/README.md) | Empty, only the agreement with the checks |

### The twelve agents

| Station | Agent | Job |
|---|---|---|
| Requirements | `requirements-engineer` | Turns a wish into a testable requirement |
| Design | `mockup-designer` | Draws greyscale mockups, so that people talk about the idea |
| Design | `click-dummy-designer` | Builds clickable HTML in brand colours, so that people talk about the feel |
| Architecture | `software-architect` | Asks questions, shows options and records the decision |
| Build | `frontend-developer` | Writes React and TypeScript, with tests |
| Build | `backend-developer` | Writes C#, Python and PostgreSQL, with tests |
| Review | `security-specialist` | Asks: who can read this? |
| Review | `ux-ui-specialist` | Asks: do I know what to do? |
| Review | `accessibility-specialist` | Asks: can everybody use it? |
| Delivery | `devops-engineer` | Writes pipelines and infrastructure as code |
| Delivery | `documentation-writer` | Writes for admins, developers and users, plus the release notes |
| Overview | `project-lead` | Builds a status report when a person asks for one |

Each file says what the job is, which tools the agent may use, where it writes and what it never does. [`AGENTS.md`](AGENTS.md#folder-ownership) lists the folders, and a gate checks them.

## Technology

The agents and checks propose React with TypeScript, C# on .NET 10, PostgreSQL 18 and Azure. This is a proposal: the agent `software-architect` asks about your situation first. [`START.md`](docs/factory/START.md#use-another-stack) lists what to change for another stack.

## Good to know

- Nobody has run the twelve agents with a Copilot account yet. Try their [example tasks](factory/evals/README.md) first.
- A gate only blocks after you have activated the ruleset, see [`SETUP.md`](docs/factory/SETUP.md). [`LIMITS.md`](docs/factory/LIMITS.md) says what is not enforced.
- You do not need twelve agents on the first day. Start with one small feature.
- The [`main` branch](https://github.com/nicolenders/agents-build-it-you-ship-it/tree/main) of this repository shows the same factory with a finished example product.

## Licence

[MIT](LICENSE). It covers the factory. You choose the licence of your product.
