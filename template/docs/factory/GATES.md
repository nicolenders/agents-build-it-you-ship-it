# Gates

A gate is a check that blocks a merge. The command `factory connect` sets the policies on `main` that make the checks count. Without these policies, a failing gate is a red cross that people can ignore.

Run all gates on your last commit before you open a pull request:

```bash
python factory/scripts/gates.py all
```

## Policies on main

| Policy | What it does |
|---|---|
| Minimum number of reviewers | One approval. A new push resets it. |
| Required reviewers | The approval has to come from the person who set up the factory. Agents cannot approve for this person. |
| Build | The pipeline [`pull-request.yml`](../../pipelines/pull-request.yml) has to be green, and it runs again when `main` has changed |
| Comment requirements | All comments have to be resolved |

Because of these policies, nobody can push to `main` directly. The agents may neither bypass nor change them.

## The checks

The pipeline has three jobs.

| Job and step | Blocks when | Why |
|---|---|---|
| **Gates** `work-record` | the record is missing or invalid, or the impact check is empty | The next person needs to know what was assumed and who is affected |
| `ownership` | an agent changed files outside its folders, or the record names somebody else than the one who opened the pull request | A role is more than a sentence in a prompt |
| `protected-tests` | an approved user test was changed by anybody but the requirements engineer, apart from removing `@pending` | An agent must not move the goal to reach it |
| `traceability` | code has no approved requirement, a criterion has no scenario, a criterion is marked as built but no test names it, or an ADR has no requirement | Every line should know why it exists |
| `spec-status` | `spec/STATUS.md` does not match the repository | Nobody sets a requirement to done by hand |
| `mockup` | a mockup contains colour | Early talks should be about the idea |
| `languages` | translation keys differ between English and German | Both languages are equal |
| `accessibility` | a pair of brand colours has too little contrast | A company colour can lock people out |
| **Build and test** scripts, API, frontend | a test fails, the API does not match its contract, or the [release notes](../releases/README.md) differ between the languages | Broken code does not move on |
| user tests | a scenario from `spec/` fails in the browser, or axe finds an accessibility problem that is not a [documented finding](../../factory/known-findings.yml) | The user test decides whether a feature works, not the code |
| backup and version before | a backup cannot be restored, or the version on `main` does not run with the database of the new version | You find out now, not on the worst day |
| **Security and infrastructure** | a commit contains a secret, a Python, npm or NuGet package has a known vulnerability, or the Bicep files do not build or lint | All of this is cheap to find now and expensive later |

## Before there is a product

All checks run from the first day. Some steps need something to test. They write `SKIPPED` into the log until the file exists that [`src/README.md`](../../src/README.md#what-the-checks-expect) names, and start on their own afterwards.

The step for the backup compares all rows of the database and the health check. It saves and reads a value like a user only after you have filled in [`infra/tests/product.sh`](../../infra/tests/product.sh).

## The impact report

The summary of the pipeline run shows which agents the work record proposes, and which ones the [impact matrix](../../factory/impact-matrix.yml) adds. It also warns when more than 400 lines changed. It never blocks.

## How the gates protect themselves

- Before an agent pushes, its host compares the changed files with its folders and runs the gates. The rules for that come from `main`. This check is an early hint for the agent. A command in the sandbox could get around it, so the pipeline decides.
- In the pipeline, the scripts and the policy come from `main` as well, so a pull request cannot loosen the rule it is measured against. A new or changed gate takes effect after it is merged.
- Azure DevOps says who opened the pull request, not the work record. Each agent has its own identity.
- The pipeline file itself comes from the pull request. [LIMITS.md](LIMITS.md) explains what that means.
- The jobs that run code of the pull request get no token and no secrets.
- People who work without an agent use `agent: human` in their record. Ownership does not limit them, all other gates do.
