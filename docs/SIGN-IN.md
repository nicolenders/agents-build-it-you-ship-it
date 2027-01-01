# How the agents sign in to Azure DevOps

There are no personal access tokens in this factory.

## The default: one identity per agent

Foundry gives every hosted agent its own identity in Microsoft Entra ID. `factory connect` adds these 13 identities to the organisation, each with the plan Basic. Azure DevOps then knows which agent opened a pull request, and the gate `ownership` compares that with the work record.

**This is not tested.** Microsoft documents that [service principals and managed identities](https://learn.microsoft.com/azure/devops/integrate/get-started/authentication/service-principal-managed-identity) can be members of an organisation. We found no official page that says the same about agent identities. A [report from June 2026](https://dev.to/astaykov/your-ai-agent-doesnt-need-a-pat-to-work-in-azure-devops-fl8) reaches Azure DevOps with an agent *user*, which is a user account that belongs to an agent identity. That may be a hint that the identity alone is not enough.

You see it in one of two places:

- `factory connect` says that Azure DevOps did not accept the identity.
- `factory test` shows an `ERROR` that leads to this page.

Add a new identity again after some minutes before you draw a conclusion, because Microsoft Entra ID needs a moment to make it known everywhere.

## The fallback

One service principal signs in for all agents. This way is documented by Microsoft.

```bash
factory sign-in shared
factory connect
factory test
```

The first command creates an application in Microsoft Entra ID, a Key Vault and a secret, and publishes the agents again. You need the right to register applications. The secret goes from Microsoft Entra ID into Key Vault. It is not in the settings of the agents and not on your computer. Each agent reads it with its own identity when it needs it.

| | One identity per agent | Shared service principal |
|---|---|---|
| Members with the plan Basic | 13 | 1 |
| Secret | None | One, expires after one year |
| Who opened a pull request | Azure DevOps knows | Azure DevOps shows the same name for all agents |
| Gate `ownership` | Compares agent and files | Trusts the name in the work record, but still sees that it was no person |
| Check before the push | Compares agent and files | The same |

Run `factory sign-in shared` again before the secret expires. It replaces the old one.

To go back, run `factory sign-in own` and then `factory connect`. The application and the Key Vault stay until you delete them.

## Another way

The sign-in is one method: `Settings.DevOpsCredential` in [`Settings.cs`](../src/Factory.Host/Settings.cs). It returns a `TokenCredential`, and nothing else in the program knows where the token comes from. Agent users would be a third way. They are not built.
