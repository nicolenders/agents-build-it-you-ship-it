# Agents Build It. You Ship It.

This repository is a small software factory. Twelve GitHub Copilot agents each do one job, from the first wish to the release notes. They work on a real product: a web application called AI Transformation Tracker. Every agent ends its work with a pull request, and a person decides whether it goes on. The repository is the example for the conference talk "Agents Build It. You Ship It."

> **An instruction is a request, a gate is a decision.**
> "Please do not change the tests" is a request. A check that blocks the merge is a gate. If a rule matters here, it becomes a gate. If it cannot be enforced, the documentation says so.

**Current state: all eight phases are done.** The product runs on your computer with one command. Eleven of twelve requirements are built, and their user tests run in a browser in every pull request. The infrastructure for Azure is described and checked, but nobody has deployed it. Nobody has run the twelve agents with a Copilot account yet. [`EVIDENCE.md`](docs/factory/EVIDENCE.md) says what was seen and what was not tested.

![The page of the key figure "People trained" with a bar chart, a table and the form to record a result](docs/images/key-figure.png)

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

## What is it made of?

| Part | What it does | Where |
|---|---|---|
| Agents | Twelve job descriptions as text files, reviewed like code | [`.github/agents/`](.github/agents), [guide](docs/developer/agents.md) |
| Shared rules | Way of working, definition of ready and done, folder ownership | [`AGENTS.md`](AGENTS.md) |
| Skills | Knowledge that several agents need, such as how to write a requirement | [`.github/skills/`](.github/skills) |
| Gates | Checks that block a merge when a rule is broken | [`docs/factory/GATES.md`](docs/factory/GATES.md), [`factory/`](factory/README.md) |
| Specification | Requirements, acceptance criteria and user tests | [`spec/`](spec/README.md) |
| Brand | Colours, type and shape as data, with tested contrast | [`brand/`](brand/README.md) |
| Product | The application that the factory builds | [`src/`](src/README.md) |
| Infrastructure | Bicep for Microsoft Azure | [`infra/`](infra/README.md), not deployed yet |
| Status report | Five pages for your slides, built from the repository | [`reports/`](reports/README.md) |
| Releases | Release notes in two languages, a container image and a software bill of materials, started by a person | [`docs/releases/`](docs/releases/README.md) |
| Documentation | Guides for admins, developers and users, the last one in English and German | [`docs/`](docs/README.md) |
| Integrations | How to let an agent read tickets from Jira or Azure DevOps. Nothing is connected. | [`docs/integrations/`](docs/integrations/README.md) |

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

### The product

The AI Transformation Tracker answers four questions about an internal AI project: what are we doing, how far are we, what did it bring, and who is responsible? It runs in English and German, and you switch without loading the page again. All people and figures in it are invented.

## What can you do with it?

**Today**

- **Start the product.** One command, no cloud account. Sign in as a viewer, a contributor or a lead, and see how the application changes. See [quick start](#quick-start).
- **Try to cheat.** Change a word in an approved user test, or sign in as a contributor and send a value straight to the API. The gate and the API both say no.
- **Ask a line of code why it exists.** The comment `REQ-007` leads from the [form](src/web/src/pages/KeyFigurePage.tsx) to the [requirement](spec/requirements/REQ-007-record-kpi-result/requirement.md), its scenarios, the [tests](src/e2e/steps/key-figures.ts) and the [reviews](spec/requirements/REQ-007-record-kpi-result/reviews).
- **Break the rollback.** Rename a database column in a migration. The pipeline starts the version before with the new database, and you see on the same day that there is no way back.
- **Get a status report without a meeting.** Two scripts read the repository and build five pages in the size of a slide. The project lead agent only adds the assessment. Each number names its source, and missing data is shown as "no data". Here is an [example](reports/README.md).
- **Turn a wish into a requirement.** Open this repository in VS Code or on github.com, choose `requirements-engineer` and tell it what you need. It asks questions before it writes anything. See [first run](#first-run-with-an-agent).
- **Follow one feature.** [`REQ-007`](spec/requirements/REQ-007-record-kpi-result/requirement.md) has a requirement, [user tests](spec/requirements/REQ-007-record-kpi-result/acceptance.feature), [mockups](spec/requirements/REQ-007-record-kpi-result/mockups) and a [click dummy](spec/requirements/REQ-007-record-kpi-result/click-dummy/record-result.html) that you can download and open in a browser. [`STATUS.md`](spec/STATUS.md) shows where each requirement stands.
- **Find the hidden mistake.** The click dummy contains one intentional accessibility problem. Ask `accessibility-specialist` to review it.
- **Take the rules.** Copy [`AGENTS.md`](AGENTS.md) into your own repository and change the folders. It works as a starting point for a team that uses several agents.
- **Catch an inaccessible brand colour.** White text on the primary violet of this demo brand reaches only 3.66:1, and normal text needs 4.5:1. A script calculates this for all colour pairs. See [quick start](#quick-start).
- **Take the gates.** They are small Python functions with a good and a bad test case each. They check who may change which folder, protect approved user tests and link code to requirements. [`GATES.md`](docs/factory/GATES.md) explains each one, and [`LIMITS.md`](docs/factory/LIMITS.md) says what they cannot do.
- **Give the demo.** Ten minutes, with exact prompts, a fallback for each step and a reset that never touches GitHub. See the [runbook](docs/factory/RUNBOOK.md).
- **See who else is affected.** Change a user test or add a field, and a comment in the pull request names the agents that should look at it, and why.
- **Swap the product.** Keep the agents and gates, replace `spec/`, `brand/` and `src/`, and build something else.

**With a Copilot plan or after the first release**

- **Send a wish down the line.** Follow one sentence from the requirement to the running feature, with a stop after every station.
- **Read a release note and follow it back.** From the published version through the test and the decision to the wish. The [notes](docs/releases/0.1.0.en.md) exist, the first release does not.

## Quick start

You need Git and Docker with Compose.

```bash
git clone https://github.com/nicolenders/agents-build-it-you-ship-it.git
cd agents-build-it-you-ship-it
docker compose up --build --wait
```

Open <http://localhost:8080> and choose Mia Muster, who is a lead. Open **Prompt training**, then **People trained**, and record a result for this month. Switch to **Deutsch** and type `72,5`. [`src/README.md`](src/README.md) explains how to develop and test.

### Check the brand colours

This needs Python 3.13 and no installation:

```bash
python factory/scripts/contrast.py
```

The output lists every colour pair with its contrast. To see the check fail, set `action.background` in [`brand/tokens.json`](brand/tokens.json) to `violet.500` and run it again. [`factory/README.md`](factory/README.md) explains how to run the gates and all tests.

### First run with an agent

You need a GitHub Copilot plan. [`SETUP.md`](docs/factory/SETUP.md) lists the settings.

**In VS Code**

1. Open the repository folder and the chat.
2. Choose `requirements-engineer` in the agent picker.
3. Write: "Team leads should be able to export the results of a year."
4. Answer the questions. Then review the two files it writes.

**On github.com**

1. Use your own copy of the repository, because the cloud agent needs write access.
2. Open the agents panel, choose the repository and then `requirements-engineer`.
3. Give it the same sentence. The cloud agent opens a draft pull request, with open questions listed in the requirement.

In both cases the result is a pull request, and you decide.

## Roadmap

Each phase is one pull request, approved by a person.

| Phase | Result | State |
|---|---|---|
| 1 | Structure, shared rules, brand tokens, licence | done |
| 2 | Schemas, ownership, impact matrix and gates with their own tests | done |
| 3 | Twelve agents, skills and handovers | done |
| 4 | Requirements, user tests, architecture decisions, mockup and click dummy | done |
| 5 | The product with API, database and web frontend, started with one command | done |
| 6 | Infrastructure, pipelines and release workflow | done |
| 7 | Status report, documentation, guides for Jira and Azure DevOps | done |
| 8 | Dress rehearsal of the complete demo | this version |

## Technology

| Area | Choice |
|---|---|
| Agents | GitHub Copilot custom agents, in VS Code and on github.com |
| Frontend | React 19.3, TypeScript 6.0, Vite 8.4, Sass 1.109 |
| Backend | C# on .NET 10 (LTS), ASP.NET Core minimal APIs, EF Core 10 |
| Database | PostgreSQL 18 |
| Product tests | xUnit 4 with Testcontainers, Vitest 5, Playwright 1.63 with the Gherkin scenarios, axe-core 4.14 |
| Factory scripts | Python 3.13, tested with pytest 9.2.0 |
| Cloud target | Azure Container Apps and Azure Database for PostgreSQL, described in Bicep 0.50 |

All packages are pinned in lock files, and container images by digest.

## Good to know

- You do not need twelve agents. Start with one feature, one agent file and one real gate.
- The pattern is not tied to one vendor. Agents as files, branches, pull requests and checks also work with other tools.
- Agents review, but they do not replace a penetration test, a test with real users or your own judgement.

## Licence

[MIT](LICENSE)
