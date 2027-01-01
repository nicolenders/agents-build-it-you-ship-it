# Gates

A gate is a check that blocks a merge. It blocks only when the ruleset from [SETUP.md](SETUP.md) is active. Without the ruleset, a failing gate is a red cross that people can ignore.

Run all gates on your last commit before you open a pull request:

```bash
python factory/scripts/gates.py all
```

| Check | Blocks when | Why | Show it failing |
|---|---|---|---|
| `build and test` | a test of the factory scripts, the API or the frontend fails, or the API does not match its contract | Broken code does not move on | Change an expected value in a test |
| `user tests` | a scenario from `spec/` fails in the browser, or axe finds an accessibility problem that is not a [documented finding](../../factory/known-findings.yml) | The user test decides whether a feature works, not the code | Change a text that a scenario expects |
| `backup and rollback` | a backup cannot be restored, or the version on `main` does not run with the database of the new version | You find out now, not on the worst day | Rename a column in a new migration |
| `infrastructure` | the Bicep files do not build or lint | Mistakes in infrastructure are expensive later | Add an unused parameter to `infra/main.bicep` |
| `security` | a commit contains a secret, or a Python, npm or NuGet package has a known vulnerability | Both are cheap to find now and expensive later | Commit a made-up token in a local clone and run Gitleaks there. Do not push it. |
| `gate / work-record` | the record is missing or invalid, or the impact check is empty | The next person needs to know what was assumed and who is affected | Open a pull request without a record |
| `gate / ownership` | an agent changed files outside its folders | A role is more than a sentence in a prompt | Let the record of `backend-developer` come with a change in `src/web/` |
| `gate / protected-tests` | an approved user test was changed by anybody but the requirements engineer, apart from removing `@pending` | An agent must not move the goal to reach it | Change a word in an `acceptance.feature` |
| `gate / traceability` | code has no approved requirement, a criterion has no scenario, a criterion is marked as built but no test names it, or an ADR has no requirement | Every line should know why it exists | Remove `@pending` without adding a test |
| `gate / spec-status` | `spec/STATUS.md` does not match the repository | Nobody sets a requirement to done by hand | Edit the file |
| `gate / mockup` | a mockup contains colour | Early talks should be about the idea | Save a mockup with one coloured pixel |
| `gate / languages` | translation keys differ between English and German | Both languages are equal | Delete one German key |
| `gate / accessibility` | a pair of brand colours has too little contrast | A company colour can lock people out | Set `action.background` to `primary.500` |
| `gate / agent-files` | an agent, skill or example task is invalid: wrong name or heading, more than 30,000 characters, a tool that is not allowed, or an agent that another agent could start | Agent files fail silently, and no agent may start another one | Add the tool `agent` to an agent file |

`build and test` also checks that the [release notes](../releases/README.md) say the same in both languages and name only requirements that are built.

## Before there is a product

All checks run from the first day, so you can require them at once. `user tests`, `backup and rollback` and parts of `build and test` and `security` need something to test. They skip these steps until the file exists that [`src/README.md`](../../src/README.md#what-the-checks-expect) names, and start on their own afterwards. Open a check to see which steps were skipped.

`backup and rollback` compares all rows of the database and the health check. It saves and reads a value like a user only after you have filled in [`infra/tests/product.sh`](../../infra/tests/product.sh).

## The impact report

The check `impact report` writes a comment that shows which agents the work record proposes, and which ones the [impact matrix](../../factory/impact-matrix.yml) adds. It also warns when more than three agent pull requests are open or when more than 400 lines changed. It never blocks.

## How the gates protect themselves

- The workflow `factory-gates.yml` takes the scripts and the policy from `main`, so a pull request cannot loosen the rule it is measured against. A new or changed gate takes effect after it is merged.
- It fetches the pull request as Git objects and reads the files as data, without a checkout.
- The workflow file itself comes from the pull request. [LIMITS.md](LIMITS.md) explains what that means.
- The tests of the product and the infrastructure run in `ci.yml` and `infra-validate.yml`, with read access only and no secrets.
- No text from a pull request is placed into a shell command.
- People who work without an agent use `agent: human` in their record. Ownership does not limit them, all other gates do.
