# Set up the factory

All commands start with `dotnet run --project src/Factory.Cli --`. This page writes `factory` instead.

## 1. Before you start

| Where | You need |
|---|---|
| Azure | The right to create resources **and** role assignments in the resource group, such as Owner, or Contributor together with Role Based Access Control Administrator. The same on the Foundry resource, if it exists already. |
| Model | Enough quota for the model in the region of the Foundry resource |
| Azure DevOps | An organisation that is connected to the **same Microsoft Entra tenant**. To add members, you have to be in the group Project Collection Administrators. |
| Billing in Azure DevOps | The organisation has to be [linked to an Azure subscription](https://learn.microsoft.com/azure/devops/organizations/billing/set-up-billing-for-your-organization-vs). Without it, you cannot add more than five users with the plan Basic, and a private project does not get the [free pipeline minutes](https://learn.microsoft.com/azure/devops/pipelines/licensing/concurrent-jobs). |
| Your computer | .NET 10 SDK, Git and the Azure CLI. Docker is not needed, because the images are built in Azure. |

Sign in with `az login --tenant YOUR-TENANT`.

## 2. Run it

`factory up` does the three steps below in this order. You can also run them one by one.

| Command | What it does | Changes something |
|---|---|---|
| `factory init` | Asks for the connection and stores your answers in `factory.local.json`. Git ignores this file. It contains ids and names, but no secret. | No |
| `factory preview` | Shows what would change in Azure. Only works if the resource group exists. | No |
| `factory deploy` | Creates the resources, builds two images in the registry and publishes 13 agents | Azure, after your "yes" |
| `factory connect` | Creates project, repository, members, rights, pipelines and policies | Azure DevOps, after your "yes" |

If a command stops with an error, repair the cause and run it again. Steps that are done are skipped or repeated without harm.

## 3. Check the connection

```bash
factory test line-manager
factory test
```

The second command asks each agent to read the product repository and say what it sees. An answer with `ERROR` and a hint to SIGN-IN.md means that Azure DevOps does not accept the identity of the agent. Then go on with [the fallback](SIGN-IN.md#the-fallback).

A test of reading proves that the sign-in works. Whether an agent may also push, you see with the first wish.

## 4. First wish

1. Open <https://ai.azure.com>, choose your project, then the agent `line-manager`, and open its playground.
2. Write your wish in one sentence. Start with something small.
3. Wait for the pull request in Azure DevOps. The first answer of an agent takes longer, because its container has to start.
4. Read it. Comment, or approve and complete it.
5. Write "go on with REQ-001".

Before the first wish, fill in `spec/constraints.md` and the brand in the product repository. Its README explains how.

## What connect sets in Azure DevOps

You can check these settings, or set them by hand if a step fails.

**Rights of each agent on the repository**

| Allowed | Denied |
|---|---|
| Read, contribute, create branch, contribute to pull requests | Administer, bypass policies when pushing, bypass policies when completing pull requests, edit policies, manage permissions, create, rename or delete a repository, create tag |

In the project, each agent is a reader. This is enough to read work items.

**Policies on `main`:** one approval that a new push resets, you as a required reviewer, a green run of the pipeline "Pull request", and all comments resolved.

**Pipelines:** "Pull request" and "Release". The first one has the variable `FACTORY_IDENTITIES`. It tells the gate which member is which agent.

## Use another region or model

The questions offer Sweden Central and `gpt-5.4-mini`. Both are only proposals. The type of the deployment decides where data is processed: `GlobalStandard` in any region, `DataZoneStandard` within the EU or the USA.

To give one agent a stronger model, create the deployment in Foundry, add it to `factory.local.json`, and run `factory deploy`:

```json
"ModelOverrides": { "software-architect": "NAME-OF-THE-DEPLOYMENT" }
```
