# Admin guide

For people who run the AI Transformation Tracker. How to develop it is in the [developer guide](../developer/README.md).

> **Ready for a demo, not for production.** There is no sign-in for production yet, see [ADR-003](../adr/003-sign-in.md). Nobody has deployed the application to Azure. What is marked with "not tested" below has never run.

## What you run

One container with the API and the web pages, and one PostgreSQL database. Nothing else is needed.

| Place | How | State |
|---|---|---|
| Your computer | `docker compose up --build --wait`, then <http://localhost:8080> | Tested in every pull request |
| Microsoft Azure | Container Apps and Azure Database for PostgreSQL, see [`infra/`](../../infra/README.md) | Builds and lints, deployment not tested |

With Docker Compose, the application can only be reached from your own computer.

## Settings

All settings are environment variables. [`src/README.md`](../../src/README.md#settings) lists them with their defaults. Three matter for the operation:

- `ConnectionStrings__Tracker` may contain a password. In Azure, a managed identity replaces it.
- `DemoSignIn__Enabled` lets anybody sign in as anybody. The application does not start with it outside of the environments `Development` and `Demo`.
- `Database__MigrateOnStart` updates the database at the start. It is on in Docker Compose and off by default.

## People and roles

| Role | May |
|---|---|
| Viewer | Read everything |
| Contributor | Also create and change activities, and add milestones and results |
| Lead | Also add key figures and record their values |

**There is no page to manage people.** In the demo you can add one in the database:

```bash
docker compose exec -T database psql -U tracker -c \
  "INSERT INTO \"People\" (\"Id\", \"Name\", \"Role\") VALUES (gen_random_uuid(), 'Nora Neumann', 'Viewer')"
```

**Do not delete people from the table.** The database refuses it as long as somebody is accountable for an activity or has recorded a value, but it does not notice contributors. [REQ-012](../../spec/requirements/REQ-012-remove-a-person/requirement.md) describes the safe way, and it is not built yet.

A session ends after at most eight hours without activity. A changed role takes effect at the next sign-in.

## Daily operation

| Question | Answer |
|---|---|
| Is it running? | `/health/live` answers with status 200 |
| Does the database answer? | `/health/ready` answers with status 200 |
| What happened? | `docker compose logs app`. Outside of development, every line is JSON. |
| Traces and logs in another system? | Set `OTEL_EXPORTER_OTLP_ENDPOINT`. Without it, nothing is sent. |
| Start again with fresh demo data? | `docker compose down --volumes`, then start. **This deletes everything that was entered.** |

## Update and go back

1. Make a [backup](../../infra/README.md#backup-and-restore).
2. Read the [release notes](../releases/README.md).
3. Start the new version. `docker compose up --build --wait` does this for the code in your folder. Update the database first if `Database__MigrateOnStart` is off.
4. Check `/health/ready`.

To go back, start the older image with the same database, see [the steps](../../infra/README.md#go-back-to-an-older-version). A test in every pull request proves that the version before still runs with the new database.

## Backup and restore

The commands are in [`infra/README.md`](../../infra/README.md#backup-and-restore). The way with Docker Compose is tested in every pull request. The way in Azure is not tested.

## Data protection

| Data | Where | For how long |
|---|---|---|
| Name and role of a person | `People` | Open, nobody has decided yet |
| Accountable person and contributors of an activity | `Activities` | Open |
| Who recorded a value | `Values` | Open |
| Session cookie | Browser of the user | At most eight hours without activity |

Before you use it with real people, somebody has to answer two questions: how long are names kept, and does the works council have to be involved? Both are in the [open points](../../project/open-points.yml). The application shows key figures per activity and has no evaluation per person.

## Troubleshooting

| Problem | Reason and solution |
|---|---|
| The start fails with "The demo sign-in must not run in the environment" | This is intended. Remove `DemoSignIn__Enabled`. |
| The page says "No sign-in has been set up for this environment" | The demo sign-in is off, and there is no other one yet |
| Port 8080 is in use | `PORT=9000 docker compose up --build --wait` |
| `/health/ready` answers with an error | The database does not answer. Look at `docker compose ps` and the connection. |
| A monthly value cannot be saved on the first day of a month | `TimeZone` decides when a month begins. The default is `Europe/Berlin`. |
