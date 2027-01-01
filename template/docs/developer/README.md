# Developer guide

For people who change the product or the factory. Start with the [main README](../../README.md) if you do not know the idea yet.

| I want to | Read |
|---|---|
| Start, change and test the product | [`src/README.md`](../../src/README.md) |
| Understand why it is built like this | [Decisions](../adr) |
| Use an agent | [README](../../README.md#work-with-the-factory) |
| Know why a check is red | [Gates](../factory/GATES.md) |
| Run the gates on my computer | [`factory/README.md`](../../factory/README.md) |
| Change the infrastructure or publish a version | [`infra/README.md`](../../infra/README.md), [releases](../releases/README.md) |
| Link requirements with Azure Boards | [Work items](../factory/WORK-ITEMS.md) |

## The proposed structure of the product

```mermaid
flowchart LR
    W["Web application<br/>src/web<br/>React, TypeScript"] -- "/api, JSON" --> A["API<br/>src/api<br/>.NET, minimal APIs"]
    A --> D[(PostgreSQL)]
    C["openapi.json<br/>the contract"] -. generates types .-> W
    A -. "a test compares" .-> C
    T["User tests<br/>src/e2e<br/>Playwright"] -- uses like a person --> W
```

Nothing of this is built yet. The checks expect these folders, and [`src/README.md`](../../src/README.md) says exactly what. The software architect asks about your situation and records the decision before anybody builds it.

## Follow a requirement through the code

Every test names its criterion. To find everything about one rule:

```bash
git grep REQ-007-AC2
```

You get the sentence in the requirement, the scenario, the tests and the code. If you change the behaviour, the requirement comes first, in its own pull request.

## Make a change

1. Check that the requirement is on `main` and ready, see the [definition of ready](../../AGENTS.md#definition-of-ready).
2. Create a branch. Write the test first, and remove `@pending` from the scenario that you build.
3. Change texts in `src/web/src/locales/en.json` and `de.json` together. The gate `languages` compares the keys.
4. Write a work record, for a person with `agent: human`. The form is in the [schema](../../factory/schemas/work-record.schema.json), and every older record is an example.
5. Commit, then run the checks:

   ```bash
   python factory/scripts/status.py
   python factory/scripts/gates.py all
   ```

6. Open one pull request. The summary of the pipeline run shows who else may be affected.

## Rules that are easy to miss

- Errors leave the API as a code, such as `month.future`. The web application has the text in both languages.
- Permissions belong into the API. Hiding a button is only convenience.
- Colours come from [`brand/tokens.json`](../../brand/README.md). Generate the stylesheet from it, and never copy a value by hand.
- A migration must let the version before keep running, otherwise the step that goes back to the version before fails. Remove a column one version after the code that uses it.
