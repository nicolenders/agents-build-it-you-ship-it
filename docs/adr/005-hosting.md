---
id: ADR-005
title: Run on Azure Container Apps
status: accepted
date: '2027-01-01'
requirements:
- REQ-001
- REQ-007
origin: setup-example
---

# ADR-005 Run on Azure Container Apps

## Context

Microsoft Azure is the target ([constraints](../../spec/constraints.md)). The product is one container image and one PostgreSQL database (ADR-001, ADR-004). The team is small, and the number of users and the budget are open. The same image should run on a laptop and in the cloud.

## Options

| Option | Advantages | Disadvantages | Cost drivers | How to reverse it |
|---|---|---|---|---|
| Azure Container Apps | Runs the image as it is, several versions side by side, no cluster to maintain | Less control over the platform | Time and size of the running containers | The image runs elsewhere. Only the Bicep module `app` is replaced. |
| Azure App Service | Well known, simple | A second version next to the running one needs slots, which depend on the plan | Size of the plan, also without users | As above |
| Azure Kubernetes Service | Full control | A cluster that somebody has to operate and update | Nodes, and people | As above |

## Decision

Azure Container Apps with Azure Database for PostgreSQL in a private network. The application signs in to the database with a managed identity, so there is no password to store or leak.

The application is closed to the internet until the sign-in with Microsoft Entra ID is built (ADR-003).

## Consequences

- Easier: a rollback starts an older image. It needs no older database, because the pipeline proves that the version before runs with the new database.
- Harder: a column can only be removed one version after the code stopped using it.
- To do now: a test for the way back and for a restored backup.
- Open: region, budget, availability and who operates it. Nobody has deployed this yet.
