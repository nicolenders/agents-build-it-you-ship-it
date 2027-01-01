# Evidence: is the factory done?

The setup was finished with a dress rehearsal on 1 January 2027. This list says what was seen, how, and what nobody has tested.

## Acceptance

| Criterion | Result | Evidence |
|---|---|---|
| Fresh clone, one command, the application runs in English and German | Yes | The check `user tests` does this with `docker compose up --build --wait` in every pull request. In the rehearsal, a fresh clone was built with an adapted Dockerfile, because the network there needs a proxy, and then opened in both languages. |
| All tests and checks pass | Yes | All checks on `main` were green before the rehearsal. The pull request that adds this page runs them again. |
| Each gate was seen failing once | Yes | See the [next table](#each-gate-in-red) |
| All twelve agent files are valid, short enough, and no other agent can start them | Yes | `gate / agent-files`. The longest has less than 3,000 characters, the limit is 30,000. |
| `REQ-007` can be followed from the wish to the release note and back | Yes, until the release | See [below](#follow-req-007). No version is published yet. |
| `spec/STATUS.md` is generated and correct | Yes | `gate / spec-status` |
| A status report exists, and every page is 1600 × 900 | Yes | [Example](../../reports/README.md). `export_report.mjs` measures each page. |
| Bicep builds and lints, and nothing was deployed | Yes | `infrastructure` |
| The guides for Jira and Azure DevOps are complete, and untested parts are marked | Yes | [Integrations](../integrations/README.md#what-was-tested). Not tested with an account. |
| No secrets, no real people, no customer names, no logo | Yes | Gitleaks searches the whole history in `security`. Names and logos were checked by reading. The licence names the author of the repository. |
| A list of the steps that only a person can do | Yes | [Setup by hand](SETUP.md#what-only-you-can-do) |

## Each gate in red

Each bad example was made in a copy of the repository and thrown away afterwards.

| Check | Bad example | What it said |
|---|---|---|
| `build and test` | Expect 6 January instead of 5 January in a frontend test | 1 of 23 tests failed |
| `user tests` | Change "Result saved" to "Saved" in the application | The scenario "Save the result of this month" did not find the message |
| `backup and rollback` | Rename the column of the monthly value | The older version answered with error 500 |
| `infrastructure` | Add an unused parameter | `no-unused-params` |
| `security` | Commit a made-up GitHub token | Gitleaks: 1 leak found |
| `gate / work-record` | Change a file without a record | "adds 0 work records, but it needs exactly one" |
| `gate / ownership` | The backend developer changes `src/web/` | "must not change this file" |
| `gate / protected-tests` | Change 72 to 73 in an approved scenario | "this user test is approved" |
| `gate / traceability` | Remove `@pending` from REQ-012 without a test | "marked as built, but no test names it" |
| `gate / spec-status` | Set a requirement to released by hand | "does not match the repository" |
| `gate / mockup` | One violet pixel | "contains colour" |
| `gate / languages` | Delete a German text | "exists in 'en' but not in 'de'" |
| `gate / accessibility` | White text on the primary violet | "3.66:1 but needs 4.5:1" |
| `gate / agent-files` | Allow an agent to start others | "the tools ['agent'] are not allowed" |

These runs were local. Apart from that, the gates also have tests with good and bad examples, which run in `build and test`.

## Follow REQ-007

| Station | Where |
|---|---|
| Wish and requirement | [`requirement.md`](../../spec/requirements/REQ-007-record-kpi-result/requirement.md) |
| User tests | [`acceptance.feature`](../../spec/requirements/REQ-007-record-kpi-result/acceptance.feature) |
| Design | [Mockups](../../spec/requirements/REQ-007-record-kpi-result/mockups), [click dummy](../../spec/requirements/REQ-007-record-kpi-result/click-dummy/record-result.html) |
| Decision | [ADR-004](../adr/004-data-storage.md) |
| Code | [API](../../src/api/Tracker.Api/KeyFigures/KeyFigureEndpoints.cs), [page](../../src/web/src/pages/KeyFigurePage.tsx) |
| Tests | [API](../../src/api/Tracker.Api.Tests/KeyFigureTests.cs), [steps of the user tests](../../src/e2e/steps/key-figures.ts) |
| Reviews | [Security, UX and accessibility](../../spec/requirements/REQ-007-record-kpi-result/reviews) |
| Record of the work | [`001-human.yml`](../../spec/requirements/REQ-007-record-kpi-result/records/001-human.yml) |
| Guide and release note | [User guide](../user/en/README.md#record-the-result-of-a-month), [0.1.0](../releases/0.1.0.en.md) |

And back: every entry of the release note ends with `(REQ-007)`, and `git grep REQ-007` finds the rest. The artefacts are marked as `setup-example`, because they were prepared during the setup and not by the twelve agents.

## What the rehearsal found

- The gates needed about 16 seconds, because they started a Git process for each file. Now one process reads all files, and they need less than one second.
- The status report said "no change" when the number of requirements had grown from 12 to 13 and none of them was built. Now it shows the old total.

## Not tested

| What | What it needs |
|---|---|
| The twelve agents with their example tasks, in VS Code and on github.com | A GitHub Copilot plan |
| The handover choices in VS Code | A GitHub Copilot plan |
| The ruleset | A person who activates it, see [SETUP.md](SETUP.md#3-protect-main) |
| The release workflow | A person who starts it |
| Deployment to Azure, restore in Azure, sign-in with the managed identity | An Azure subscription |
| Sign-in with Microsoft Entra ID | It is not built, see [ADR-003](../adr/003-sign-in.md) |
| Jira and Azure DevOps | An account for each |
| Firefox, Safari and screen readers | A person with these tools |
| Python scripts on Windows | A person with Windows |
