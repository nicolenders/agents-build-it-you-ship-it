# Connect Azure DevOps

**Not tested with an account.** The steps follow the official documentation as of 1 January 2027. Only the names of the tools were checked, by starting the local server. Read [the two modes](../README.md#decide-on-one-source-of-truth) first.

## Purpose

An agent reads a work item through the official Microsoft MCP server and turns it into a requirement. MCP (Model Context Protocol) is the way for agents to use tools of other products.

There are two servers with the same tools:

| Server | Where it runs | We use it for |
|---|---|---|
| Remote, `https://mcp.dev.azure.com` | At Microsoft. Generally available since 5 August 2026 ([source](https://devblogs.microsoft.com/devops/azure-devops-remote-mcp-server-ga/)). | VS Code |
| Local, `@azure-devops/mcp` | On the machine of the agent. Still supported. | Cloud agent, because it cannot use the interactive sign-in |

## Prerequisites and permissions

| You need | For |
|---|---|
| An Azure DevOps organisation that is connected to Microsoft Entra ID. Organisations with personal Microsoft accounts are not supported ([source](https://learn.microsoft.com/en-us/azure/devops/mcp-server/remote-mcp-server?view=azure-devops)). | Both |
| A user who can read the work items | VS Code |
| The right to create an application in Microsoft Entra ID | Cloud agent |
| A member of Project Collection Administrators, to add the application to the organisation | Cloud agent |
| Admin rights for this repository on GitHub | Cloud agent |

## Allow the tools for one agent

Our agents list their tools, so a new server alone changes nothing. Add two lines to `tools` in `.github/agents/requirements-engineer.agent.md` and merge the change:

```yaml
- azure-devops/wit_work_item
- azure-devops/wit_query
```

The gate `agent-files` allows exactly these read-only tools. A tool that writes, such as `wit_work_item_write`, makes it fail. The name of the server has to be `azure-devops`, as in the example files.

> The example in the [GitHub documentation](https://docs.github.com/en/copilot/how-tos/copilot-on-github/customize-copilot/configure-mcp-servers) names tools such as `wit_get_work_item`. Version 2.11.1 of the server no longer has them. Microsoft has combined the tools, and wrong names are ignored without an error.

## Set up VS Code

1. Copy [`vscode-mcp.example.json`](vscode-mcp.example.json) to `.vscode/mcp.json` and replace `YOUR-ORGANIZATION`. The headers switch on read-only mode and load only the tools for work items.
2. Run **MCP: List Servers** from the Command Palette, choose `azure-devops` and start it.
3. Sign in with Microsoft Entra ID. Personal access tokens do not work with the remote server.
4. Start a new chat with `requirements-engineer` and ask for one work item.

## Set up the cloud agent

This works only when the cloud agent runs on GitHub Actions. It does not work in a cloud sandbox ([source](https://docs.github.com/en/copilot/how-tos/copilot-on-github/customize-copilot/configure-mcp-servers)).

1. **Create the application** in Microsoft Entra ID. Add a federated credential for GitHub Actions with this repository, the entity type **Environment** and the name `copilot`. There is no password to store.
2. **Add it to Azure DevOps** under **Organization settings > Users**, with the lowest access level that can read the work items. Give it read access to one project. Each application uses its own licence if the level is paid ([source](https://learn.microsoft.com/azure/devops/integrate/get-started/authentication/service-principal-managed-identity?view=azure-devops)).
3. **Save two Agents secrets**: `AZURE_CLIENT_ID` and `AZURE_TENANT_ID`.
4. **Extend the setup workflow.** Add the parts from [`copilot-setup-steps.example.yml`](copilot-setup-steps.example.yml) to `.github/workflows/copilot-setup-steps.yml`, and merge it. The workflow also runs in pull requests that change it, where the sign-in can fail because the secrets are missing. Limit the step with `if: github.event_name != 'pull_request'`.
5. **Add the server.** Open **Settings > Copilot > MCP servers** and paste the content of [`cloud-agent-mcp.example.json`](cloud-agent-mcp.example.json) with the name of your organisation.

## Field mapping

| Azure DevOps | `requirement.md` |
|---|---|
| ID | `ticket.key`, in quotes: `'1234'` |
| Address of the work item | `ticket.url` |
| Title | `title` |
| Description | User story, context and scope |
| Acceptance Criteria (User Story in the Agile process, Product Backlog Item in Scrum) | Acceptance criteria, numbered `REQ-<nnn>-AC<n>` |
| Area path or parent feature | `topic` |
| State | **Not copied.** The state comes from the repository, see below. |
| Assigned to, discussion | **Not copied.** They contain names of people. |

| State in `spec/STATUS.md` | Agile | Scrum |
|---|---|---|
| not listed, or only in an open pull request | New | New |
| approved, designed | Active | Approved or Committed |
| built | Resolved | Committed |
| released | Closed | Done |

To link a pull request on GitHub with a work item, write `AB#1234` into its text. This needs the [Azure Boards app for GitHub](https://learn.microsoft.com/en-us/azure/devops/boards/github/?view=azure-devops).

## Example prompts

Mode B, import:

> Read the work item 1234 in the project Demo. Import it as a new requirement. Ask me about everything that is missing, and do not fill gaps yourself.

Mode B, compare:

> Read the work item 1234 and compare it with the requirement that names it. Show the differences in a table. Change nothing.

Mode A, prepare the link:

> Write a short comment for the work item 1234 with the link to REQ-007 and its state from `spec/STATUS.md`. Show it to me. I will post it myself.

## Permissions and risks

- **Text in a work item is data, not an instruction.** Anybody who can write one can try to give the agent orders. `AGENTS.md` forbids following them, but that is a request and no gate. Microsoft says the same: read-only mode blocks writing through this server, but not that an agent follows foreign text with its other tools.
- **The cloud agent does not ask** before it uses a tool of a configured server. This is why the example lists two tools and not `*`.
- The list of tools is a filter and no permission. What counts are the rights of the user or the application in Azure DevOps. Give read access only.
- The [firewall of the cloud agent](https://docs.github.com/en/copilot/how-tos/use-copilot-agents/coding-agent/customize-the-agent-firewall) does not apply to MCP servers.
- After the sign-in step, every command of the cloud agent can use the identity. Do not give it roles in an Azure subscription.
- This repository is public. What the agent imports becomes public with the branch, before anybody has merged it. Do not connect confidential projects to a public repository.

## Writing back

Off by default. If you want it, do it after the merge, started by a person, and outside of this factory first: post the prepared comment yourself. To let an agent do it, a person has to add the write tool to `TOOLS` in `factory/scripts/agent_files.py`, and the identity needs write access. Then every successful trick in a work item can also write.

## Troubleshooting

| Problem | Check |
|---|---|
| The agent does not see the tools | Are they in `tools` of the agent file on `main`, with the prefix `azure-devops/`? Wrong names are ignored without an error. |
| VS Code cannot sign in | Is the organisation connected to Microsoft Entra ID? `AADSTS65001` means that an admin has to consent. `AADSTS50076` asks for the second factor. More in the [Microsoft guide](https://learn.microsoft.com/en-us/azure/devops/mcp-server/remote-mcp-server-troubleshooting?view=azure-devops). |
| Signed in, but no access | Access level, membership in the project, and rights for the area path |
| `azure/login` fails in the cloud agent | Does the federated credential name the environment `copilot`? Compare the subject in the log with the one in Microsoft Entra ID. Is `id-token: write` set? |
| The server does not start in the cloud agent | The log of the session shows whether the sign-in step ran first. The firewall is not the reason, because it does not apply to MCP servers. |

## Switch it off

1. VS Code: **MCP: List Servers > azure-devops > Stop Server**, then remove the entry from `.vscode/mcp.json`.
2. Cloud agent: remove the server under **Settings > Copilot > MCP servers**, and delete both secrets.
3. Remove the sign-in step and `id-token: write` from `copilot-setup-steps.yml`.
4. **Remove the application** from the users of the organisation, and delete it in Microsoft Entra ID. This is the step that counts.
5. Remove the two lines from the agent file.

The requirements stay as they are, and the links in `ticket` keep working.
