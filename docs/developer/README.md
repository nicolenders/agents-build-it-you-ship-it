# Developer guide

For people who change the product or the factory. Start with the [main README](../../README.md) if you do not know the idea yet.

| I want to | Read |
|---|---|
| Start, change and test the product | [`src/README.md`](../../src/README.md) |
| Understand why it is built like this | [Decisions](../adr) |
| Use or change an agent | [Agents for developers](agents.md) |
| Know why a check is red | [Gates](../factory/GATES.md) |
| Run the gates on my computer | [`factory/README.md`](../../factory/README.md) |
| Change the infrastructure or publish a version | [`infra/README.md`](../../infra/README.md), [releases](../releases/README.md) |
| Read requirements from Jira or Azure DevOps | [Integrations](../integrations/README.md) |

## The product in one picture

```mermaid
flowchart LR
    W["Web application<br/>src/web<br/>React, TypeScript"] -- "/api, JSON" --> A["API<br/>src/api<br/>.NET, minimal APIs"]
    A -- EF Core --> D[(PostgreSQL)]
    C["openapi.json<br/>the contract"] -. generates types .-> W
    A -. "a test compares" .-> C
    T["User tests<br/>src/e2e<br/>Playwright"] -- uses like a person --> W
```

The API is divided by topic, not by technical layer: `Activities`, `KeyFigures`, `People` and `Access` ([ADR-001](../adr/001-architecture-style.md)). Each folder contains its endpoints, rules and database mapping. One container delivers the API and the web pages.

## Follow a requirement through the code

Every test names its criterion. To find everything about one rule:

```bash
git grep REQ-007-AC2
```

You get the sentence in the requirement, the scenario, the tests and the code. If you change the behaviour, the requirement comes first, in its own pull request.

## Make a change

1. Check that the requirement is on `main` and ready, see the [definition of ready](../../AGENTS.md#definition-of-ready).
2. Create a branch. Write the test first, and remove `@pending` from the scenario that you build.
3. Change texts in `src/web/src/locales/en.json` and `de.json` together. A test compares the keys.
4. Write a work record, for a person with `agent: human`. Copy the form from the skill [`work-record`](../../.github/skills/work-record/SKILL.md).
5. Commit, then run the checks:

   ```bash
   python factory/scripts/status.py
   python factory/scripts/gates.py all
   ```

6. Open one pull request. The comment below it shows who else may be affected.

## Rules that are easy to miss

- Errors leave the API as a code, such as `month.future`. The web application has the text in both languages.
- Permissions belong into the API. Hiding a button is only convenience.
- Colours come from [`brand/tokens.json`](../../brand/README.md). `npm run generate` writes them into the stylesheet, so never edit `_tokens.scss` by hand.
- A migration must let the version before keep running, otherwise `backup and rollback` fails. Remove a column one version after the code that uses it.
