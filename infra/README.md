# Infrastructure

Bicep files for Microsoft Azure. **Nobody has deployed them yet.** They build and lint without warnings, and that is all that has been checked. No workflow deploys anything: a person starts every deployment.

```mermaid
flowchart LR
    U([User]) -- HTTPS --> A
    subgraph Azure resource group
        subgraph Private network
            A[Container App<br/>API and frontend]
            D[(Azure Database<br/>for PostgreSQL)]
        end
        A -- managed identity,<br/>no password --> D
        A -- logs --> L[Log Analytics]
        A -- traces --> I[Application Insights]
    end
    R[GitHub Container Registry] -- image --> A
```

| Path | Content |
|---|---|
| [`main.bicep`](main.bicep) | Puts the modules together |
| [`main.bicepparam`](main.bicepparam) | Example values. Copy it for each environment. |
| [`modules/`](modules) | Network, monitoring, database and application |
| [`scripts/sbom.sh`](scripts/sbom.sh) | Writes the software bill of materials |
| [`tests/`](tests) | Validation, backup and rollback. All of them run in CI. |

[ADR-005](../docs/adr/005-hosting.md) explains why it looks like this.

## Before you deploy

- **There is no sign-in for production yet.** The application starts, but nobody can sign in, because the demo sign-in does not run there. `publicAccess` is off for this reason. Build the sign-in from [ADR-003](../docs/adr/003-sign-in.md) first.
- **The image has to exist.** The [release workflow](../docs/releases/README.md#publish) creates it. The package has to be public, or the Container App needs access to the registry.
- **It costs money.** At least one container and the database run all the time. Use the [pricing calculator](https://azure.microsoft.com/pricing/calculator/).
- You need the Azure CLI with Bicep, and the right to create resources in the resource group.

## Check and deploy by hand

```bash
infra/tests/validate.sh

az group create --name rg-tracker-demo --location germanywestcentral
az deployment group what-if --resource-group rg-tracker-demo --parameters infra/main.bicepparam
az deployment group create  --resource-group rg-tracker-demo --parameters infra/main.bicepparam
```

Read the output of `what-if` before you go on. It shows what would be created, changed or deleted.

To deploy from a pipeline later, use OIDC federation (workload identity federation) with `azure/login` instead of a stored secret, and a GitHub environment with a required reviewer.

## Go back to an older version

Deploy the older image again. Its digest is at the end of its release notes on GitHub.

```bash
az containerapp update --name ca-tracker --resource-group rg-tracker-demo --image ghcr.io/OWNER/NAME@sha256:...
```

The database stays as it is. [`tests/rollback.sh`](tests/rollback.sh) proves in every pull request that the version before runs with the new database. The test fails if a change removes something that the older version still needs. Each migration also has a way back, and a test runs it, but that way loses the data in the removed columns.

On your own computer, the same works with `APP_IMAGE`:

```bash
APP_IMAGE=ghcr.io/OWNER/NAME:0.1.0 docker compose up --no-build --wait
```

## Backup and restore

**In Azure**, the database service makes backups on its own and keeps them for `backupRetentionDays`, 14 by default. A restore creates a new server with the state of a chosen time:

```bash
az postgres flexible-server restore --resource-group rg-tracker-demo \
  --name NEW_SERVER --source-server OLD_SERVER --restore-time "2027-01-31T13:10:00Z"
```

Then change the connection of the application to the new server. Not tested, including the network and the managed identity on the new server.

**On your own computer:**

```bash
docker compose exec -T database pg_dump --username tracker --format custom > tracker.backup
docker compose stop app
docker compose exec -T database pg_restore --username tracker --dbname tracker --clean --if-exists < tracker.backup
docker compose start app
```

[`tests/backup-restore.sh`](tests/backup-restore.sh) saves a value, makes a backup, deletes the database, restores it and looks for the value.
