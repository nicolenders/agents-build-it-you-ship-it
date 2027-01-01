---
id: ADR-004
title: Store data in PostgreSQL
status: accepted
date: '2027-01-01'
requirements:
- REQ-002
- REQ-003
- REQ-004
- REQ-006
- REQ-007
- REQ-010
- REQ-012
origin: setup-example
---

# ADR-004 Store data in PostgreSQL

## Context

Activities, people, key figures and monthly values refer to each other. There is one value per key figure and month, and the database should guarantee that. The quick start runs on a laptop without a cloud account. The production target is Microsoft Azure.

## Options

| Option | Advantages | Disadvantages | Cost drivers | How to reverse it |
|---|---|---|---|---|
| PostgreSQL | Relations and unique rules in the database, same engine on the laptop and as a managed service in Azure, open source | Schema changes need migrations | Size of the server, backup storage | Standard SQL and EF Core limit the work, but data has to be moved |
| Azure SQL Database | Managed, well known in .NET teams | The local container has its own licence terms and differs from the service | Size of the database | As above |
| Document database | Flexible structure | Relations and the rule "one value per month" become the job of the application | Requests and storage | New data model |

## Decision

PostgreSQL, accessed with EF Core and the Npgsql provider. In Azure, the target is Azure Database for PostgreSQL. A unique index guarantees one value per key figure and month.

## Consequences

- Easier: integration tests run against the same engine as production.
- Harder: every schema change is a migration with a way back.
- To do now: run integration tests in a real PostgreSQL container, not in memory.
