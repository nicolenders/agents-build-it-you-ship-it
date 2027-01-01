# Product: AI Transformation Tracker

| Folder | Content | Stack |
|---|---|---|
| `web/` | Frontend | React 19, TypeScript 6, Vite 8, Sass |
| `api/` | Backend | C# on .NET 10 (LTS), ASP.NET Core minimal APIs, EF Core 10 with PostgreSQL 18 |
| `e2e/` | Runs the scenarios in `spec/` and the accessibility checks in a browser | Playwright, playwright-bdd, axe-core |
| `Dockerfile` | One image with the API and the built frontend | |

## Start it

You need Docker with Compose. In the root of the repository:

```bash
docker compose up --build --wait
```

Open <http://localhost:8080> and choose a person. `PORT=9000` in front of the command uses another port. `docker compose down` stops everything, and `docker compose down --volumes` also deletes the data.

Every scenario resets the demo data. To do it by hand:

```bash
curl -X POST -H "X-Demo-Reset: yes" http://localhost:8080/api/demo/reset
```

## Develop

You need the .NET SDK 10 and Node 22.12 or newer. The first command starts only the database, and makes it reachable from your computer:

```bash
docker run --rm -d --name tracker-dev -p 127.0.0.1:5432:5432 -e POSTGRES_USER=tracker -e POSTGRES_PASSWORD=local-demo-only postgres:18-alpine
dotnet run --project src/api/Tracker.Api      # http://localhost:5080
cd src/web && npm ci && npm run dev           # http://localhost:5173
```

Run the `dotnet` command from `src/api` if your default SDK is another version, because `global.json` is there.

## Test

| What | Command | Needs |
|---|---|---|
| API, against a real PostgreSQL | `dotnet test --solution Tracker.slnx` in `src/api` | Docker |
| Frontend | `npm run generate`, `npm run lint` and `npm test` in `src/web` | |
| User tests and accessibility | `npm ci`, `npx playwright install chromium` and `npm test` in `src/e2e` | The application started with Docker Compose |

## The contract between API and frontend

[`api/openapi.json`](api/openapi.json) is the contract. A test fails when the API no longer matches it. The frontend generates its types from it, so a field that disappears breaks the build of the frontend. After a change of the API:

```bash
cd src/api && UPDATE_CONTRACT=1 dotnet test --solution Tracker.slnx
cd ../web && npm run build
```

## Change the database

```bash
cd src/api && dotnet tool restore
dotnet ef migrations add NameOfTheChange --project Tracker.Api --output-dir Data/Migrations
```

## Settings

| Setting | Meaning | Default |
|---|---|---|
| `ConnectionStrings__Tracker` | Connection to PostgreSQL | none |
| `DemoSignIn__Enabled` | Sign-in without a password. The start fails outside of `Development` and `Demo`. | `false` |
| `Database__MigrateOnStart` | Updates the database at the start | `false` |
| `TimeZone` | Decides which month it is | `Europe/Berlin` |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | Sends logs, and traces of requests and database calls | none, nothing is sent |

`/health/live` says that the process runs, `/health/ready` that the database answers. Outside of `Development`, logs are written as JSON.
