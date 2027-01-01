# Gates

A gate is a check that blocks a merge. It blocks only when the ruleset from [SETUP.md](SETUP.md) is active. Without the ruleset, a failing gate is a red cross that people can ignore.

Run all gates on your last commit before you open a pull request:

```bash
python factory/scripts/gates.py all
```

| Check | Blocks when | Why | Show it failing |
|---|---|---|---|
| `build and test` | a test fails | Broken code does not move on | Change an expected value in a test |
| `security` | a commit contains a secret, or a Python package has a known vulnerability | Both are cheap to find now and expensive later | Commit a made-up token in a local clone and run Gitleaks there. Do not push it. |
| `gate / work-record` | the record is missing or invalid, or the impact check is empty | The next person needs to know what was assumed and who is affected | Open a pull request without a record |
| `gate / ownership` | an agent changed files outside its folders | A role is more than a sentence in a prompt | Let the record of `backend-developer` come with a change in `src/web/` |
| `gate / protected-tests` | an approved user test was changed by anybody but the requirements engineer, apart from removing `@pending` | An agent must not move the goal to reach it | Change a word in an `acceptance.feature` |
| `gate / traceability` | code has no approved requirement, a criterion has no scenario, a criterion is marked as built but no test names it, or an ADR has no requirement | Every line should know why it exists | Remove `@pending` without adding a test |
| `gate / spec-status` | `spec/STATUS.md` does not match the repository | Nobody sets a requirement to done by hand | Edit the file |
| `gate / mockup` | a mockup contains colour | Early talks should be about the idea | Save a mockup with one violet pixel |
| `gate / languages` | translation keys differ between English and German | Both languages are equal | Delete one German key |
| `gate / accessibility` | a pair of brand colours has too little contrast | A company colour can lock people out | Set `action.background` to `violet.500` |
| `gate / agent-files` | an agent, skill or example task is invalid: wrong name or heading, more than 30,000 characters, a tool that is not allowed, or an agent that another agent could start | Agent files fail silently, and no agent may start another one | Add the tool `agent` to an agent file |

Still to come: user tests, the automated accessibility check of the application and dependency checks for .NET and Node (phase 5), and the infrastructure check (phase 6).

## The impact report

The check `impact report` writes a comment that shows which agents the work record proposes, and which ones the [impact matrix](../../factory/impact-matrix.yml) adds. It also warns when more than three agent pull requests are open or when more than 400 lines changed. It never blocks.

## How the gates protect themselves

- The workflow `factory-gates.yml` uses `pull_request_target`. Workflow, scripts and policy come from `main`, so a pull request cannot loosen its own gate. A change to a gate takes effect after it is merged.
- That event is risky if it runs code from the pull request. This workflow does not: it fetches the pull request as Git objects and reads the files as data, without a checkout.
- The tests of the product run in `ci.yml` with the normal `pull_request` event, read access only and no secrets.
- No text from a pull request is placed into a shell command.
- People who work without an agent use `agent: human` in their record. Ownership does not limit them, all other gates do.
