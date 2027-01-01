# Product

There is no product yet, only the harness for its user tests in `e2e/`. The agents create the rest, one requirement at a time.

| Folder | Content | Proposed stack | Who |
|---|---|---|---|
| `web/` | Frontend | React, TypeScript, Vite, Sass | `frontend-developer` |
| `api/` | Backend | C# on .NET 10 (LTS), ASP.NET Core minimal APIs, PostgreSQL 18 | `backend-developer` |
| [`e2e/`](e2e) | Runs the scenarios in `spec/` and the accessibility checks in a browser | Playwright, playwright-bdd, axe-core | `frontend-developer` |
| `Dockerfile` | One image with the API and the built frontend | | `devops-engineer` |

The `main` branch of [the repository this template comes from](https://github.com/nicolenders/agents-build-it-you-ship-it/tree/main/src) contains a finished product with this structure. Look there if you need an example.

## What the checks expect

A check skips its step until the file in the second column exists.

| Part | Starts with the file | Has to work |
|---|---|---|
| API | `src/api/<name>.slnx` | `dotnet restore --locked-mode` with lock files in the repository, and `dotnet test --solution`. For .NET 10, this needs `"test": { "runner": "Microsoft.Testing.Platform" }` in `src/api/global.json`. |
| Frontend | `src/web/package.json` | `npm ci`, `npm run build`, `npm run lint` and `npm test` |
| Languages | `src/web/src/locales/en.json` and `de.json` | The same keys in both files |
| Application | `src/Dockerfile` | `docker compose up --build --wait` with the [`compose.yaml`](../compose.yaml) in the root |

## What the application has to do

`compose.yaml` and the files in [`infra/`](../infra/README.md) rely on this:

| Agreement | Meaning |
|---|---|
| Port 8080 | The container delivers the API and the web pages there |
| `/health/live` | The process runs |
| `/health/ready` | The database answers |
| `ConnectionStrings__Database` | Connection to PostgreSQL. In Azure, it contains no password. |
| `Database__MigrateOnStart` | `true` updates the database at the start |
| `Database__ManagedIdentityClientId` | Only in Azure: the identity that signs in to the database |
| Read-only file system | Only `/tmp` can be written |

## User tests

The harness works without a product: it checks every click dummy for accessibility.

```bash
cd src/e2e
npm ci
npx playwright install chromium
npm test
```

It runs every scenario in `spec/requirements/` that does not carry the tag `@pending`, against <http://localhost:8080> or the address in `APP_URL`. Write the steps in `e2e/steps/`, and add each new page to the list `PAGES` in [`e2e/checks/accessibility.spec.ts`](e2e/checks/accessibility.spec.ts).

## Another stack

The stack is a proposal. Most of the factory does not know it. If your software architect decides for something else, a person changes these places:

| Place | What it assumes |
|---|---|
| `backend-developer`, `frontend-developer` and `devops-engineer` in the repository of the factory | C#, PostgreSQL, React, TypeScript, Bicep. Publish the agents again afterwards. |
| `CODE`, `NOT_CODE`, `TEST_FILES` and `LOCALES` in [`gates.py`](../factory/scripts/gates.py) | Where code, tests and texts are |
| [`ownership.yml`](../factory/ownership.yml), [`impact-matrix.yml`](../factory/impact-matrix.yml) and the table in [`AGENTS.md`](../AGENTS.md#folder-ownership) | Folders |
| [`pull-request.yml`](../pipelines/pull-request.yml) | Commands to build and test |
| [`compose.yaml`](../compose.yaml), [`infra/`](../infra/README.md) | PostgreSQL, Azure Container Apps |
