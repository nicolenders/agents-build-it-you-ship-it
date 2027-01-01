# Infrastructure

Bicep files for Microsoft Azure, as a starting point. **Nobody has deployed them yet**, and your software architect may decide for something else. They build and lint without warnings, and that is all that has been checked. No pipeline deploys anything: a person starts every deployment.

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
    R[Your container registry] -- image --> A
```

| Path | Content |
|---|---|
| [`main.bicep`](main.bicep) | Puts the modules together |
| [`main.bicepparam`](main.bicepparam) | Example values. Copy it for each environment. |
| [`modules/`](modules) | Network, monitoring, database and application |
| [`scripts/sbom.sh`](scripts/sbom.sh) | Writes the software bill of materials |
| [`tests/`](tests) | Validation, backup and rollback. All of them run in the pipeline, the last two as soon as there is a product. |

They expect an application that follows [`src/README.md`](../src/README.md#what-the-application-has-to-do). Let the agent `software-architect` check the choice against [`constraints.md`](../spec/constraints.md) and record it as an ADR before anybody deploys.

## Before you deploy

- **Decide how people sign in.** `publicAccess` is off until you have built and tested it.
- **The image has to exist.** The [release pipeline](../docs/releases/README.md#publish) builds it, and you push it to a registry. The Container App needs access to this registry.
- **It costs money.** At least one container and the database run all the time. Use the [pricing calculator](https://azure.microsoft.com/pricing/calculator/).
- You need the Azure CLI with Bicep, and the right to create resources in the resource group.

## Check and deploy by hand

```bash
infra/tests/validate.sh

az group create --name rg-product-test --location YOUR_REGION
az deployment group what-if --resource-group rg-product-test --parameters infra/main.bicepparam
az deployment group create  --resource-group rg-product-test --parameters infra/main.bicepparam
```

Read the output of `what-if` before you go on. It shows what would be created, changed or deleted.

To deploy from a pipeline later, use a service connection with workload identity federation instead of a stored secret, and an environment in Azure Pipelines with a required approval.

## Go back to an older version

Deploy the older image again. Your registry shows its digest.

```bash
az containerapp update --name ca-SHORT_NAME --resource-group rg-product-test --image YOUR_REGISTRY.azurecr.io/product@sha256:...
```

The database stays as it is. [`tests/rollback.sh`](tests/rollback.sh) starts the version before with the new database in every pull request. It sees only what the health check and [`tests/product.sh`](tests/product.sh) look at, so fill in that file.

On your own computer, the same works with `APP_IMAGE`:

```bash
APP_IMAGE=YOUR_REGISTRY.azurecr.io/product:0.1.0 docker compose up --no-build --wait
```

## Backup and restore

**In Azure**, the database service makes backups on its own and keeps them for `backupRetentionDays`, 14 by default. A restore creates a new server with the state of a chosen time:

```bash
az postgres flexible-server restore --resource-group rg-product-test \
  --name NEW_SERVER --source-server OLD_SERVER --restore-time "2027-01-31T13:10:00Z"
```

Then change the connection of the application to the new server. Not tested, including the network and the managed identity on the new server.

**On your own computer:**

```bash
docker compose exec -T database pg_dump --username app --format custom > product.backup
docker compose stop app
docker compose exec -T database pg_restore --username app --dbname app --clean --if-exists < product.backup
docker compose start app
```

[`tests/backup-restore.sh`](tests/backup-restore.sh) makes a backup, deletes the database, restores it and compares all rows.
