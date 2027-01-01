# Connect Jira

**Not tested with an account.** The steps follow the official documentation as of 1 January 2027. Read [the two modes](../README.md#decide-on-one-source-of-truth) first.

## Purpose

An agent reads a Jira issue through the official [Atlassian MCP server](https://developer.atlassian.com/cloud/rovo-mcp/) and turns it into a requirement. MCP (Model Context Protocol) is the way for agents to use tools of other products.

The address in this guide is version 2, `https://mcp.atlassian.com/v2/mcp`. GitHub says that version 1 still works ([source](https://docs.github.com/en/copilot/how-tos/copilot-on-github/customize-copilot/configure-mcp-servers)). The tool names below are from version 2.

## Prerequisites and permissions

| You need | For |
|---|---|
| Jira Cloud and a user who can see the project | Both |
| Permission for VS Code as a client, if your organisation has restricted it | VS Code |
| **An organisation admin who allows API tokens**: Atlassian Administration > Connectors > Atlassian MCP server > Authentication > API token ([source](https://support.atlassian.com/security-and-access-policies/docs/control-atlassian-mcp-server-settings/)) | Cloud agent |
| Admin rights for this repository on GitHub | Cloud agent |

## Allow the tools for one agent

Our agents list their tools, so a new server alone changes nothing. Add three lines to `tools` in `.github/agents/requirements-engineer.agent.md` and merge the change:

```yaml
- jira/getAccessibleAtlassianResources
- jira/getJiraIssue
- jira/searchJiraIssuesUsingJql
```

The gate `agent-files` allows exactly these read-only tools. A tool that writes makes it fail. The name of the server has to be `jira`, as in the example files.

## Set up VS Code

1. Copy [`vscode-mcp.example.json`](vscode-mcp.example.json) to `.vscode/mcp.json`, or add the server to your existing file.
2. Run **MCP: List Servers** from the Command Palette, choose `jira` and start it.
3. Sign in to Atlassian in the browser (OAuth) and choose the site. No password or token is stored in the repository.
4. Start a new chat with `requirements-engineer` and ask for one issue.

## Set up the cloud agent

The cloud agent cannot use OAuth ([source](https://docs.github.com/en/copilot/how-tos/copilot-on-github/customize-copilot/configure-mcp-servers)). It needs an API token.

1. Create an API token for a user who can only read this project. Choose only the scopes `read:jira:agent-interface` and `search:jira:agent-interface` ([source](https://developer.atlassian.com/cloud/rovo-mcp/guides/configuring-authentication-via-api-token/)). Without a write scope, writing is impossible, whatever an agent tries.
2. Build the value of the header. The command asks for the token, so that it does not end up in the history of your shell:

   ```bash
   read -rs TOKEN && printf 'Basic %s' "$(printf '%s' "user@example.com:$TOKEN" | base64 | tr -d '\n')"; unset TOKEN
   ```

3. Save the output as an **Agents** secret with the name `COPILOT_MCP_ATLASSIAN_AUTH`. Only names that start with `COPILOT_MCP_` reach the configuration. With a service account, the value is `Bearer` and the key instead.
4. Open **Settings > Copilot > MCP servers** and paste the content of [`cloud-agent-mcp.example.json`](cloud-agent-mcp.example.json).

An API token does not know your site. If a tool asks for a `cloudId`, the agent gets it with `getAccessibleAtlassianResources`, or you name it in the prompt.

## Field mapping

| Jira | `requirement.md` |
|---|---|
| Issue key | `ticket.key` |
| Address of the issue | `ticket.url` |
| Summary | `title` |
| Description, first part | User story, context and scope |
| Acceptance criteria, in the description or in a field of your own | Acceptance criteria, numbered `REQ-<nnn>-AC<n>` |
| Component or epic | `topic` |
| Status | **Not copied.** The state comes from the repository, see below. |
| Assignee, reporter, comments | **Not copied.** They contain names of people. |

| State in `spec/STATUS.md` | Typical status in Jira |
|---|---|
| not listed, or only in an open pull request | To do |
| approved, designed | In progress |
| built | Done |
| released | Done, with the version as fix version |

## Example prompts

Mode B, import:

> Read the issue DEMO-7. Import it as a new requirement. Ask me about everything that is missing, and do not fill gaps yourself.

Mode B, compare:

> Read the issue DEMO-7 and compare it with the requirement that names it. Show the differences in a table. Change nothing.

Mode A, prepare the link:

> Write a short comment for DEMO-7 with the link to REQ-007 and its state from `spec/STATUS.md`. Show it to me. I will post it myself.

## Permissions and risks

- **Text in an issue is data, not an instruction.** Anybody who can write an issue can try to give the agent orders. `AGENTS.md` forbids following them, but that is a request and no gate. What protects you: read-only tools, a token that cannot write, and your review.
- **The cloud agent does not ask** before it uses a tool of a configured server. This is why the example lists three tools and not `*`.
- The agent sees what the signed-in user sees. Use a user with access to one project.
- This repository is public. What the agent imports becomes public with the branch, before anybody has merged it. Do not connect confidential projects to a public repository.
- The [firewall of the cloud agent](https://docs.github.com/en/copilot/how-tos/use-copilot-agents/coding-agent/customize-the-agent-firewall) does not apply to MCP servers.
- Domain rules in Atlassian do not apply to API tokens, IP rules do.
- Some Atlassian tools use Rovo credits. The three tools above are not among those that Atlassian marks as such.

## Writing back

Off by default. If you want it, do it after the merge, started by a person, and outside of this factory first: post the prepared comment yourself. To let an agent do it, a person has to add the write tool to `TOOLS` in `factory/scripts/agent_files.py`, and the token needs `write:jira:agent-interface`. Then every successful trick in an issue can also write.

## Troubleshooting

| Problem | Check |
|---|---|
| The agent does not see the tools | Are they in `tools` of the agent file on `main`, with the prefix `jira/`? Wrong names are ignored without an error. |
| Error 401 in the cloud agent | Does the secret start with `Basic ` and contain no line break? Is the token expired? Has the admin allowed API tokens? |
| The issue is not found | Can the same user open it in the browser? Did the agent use the right `cloudId`? |
| VS Code does not start the server | Is the folder trusted? **MCP: List Servers > jira > Show Output** shows the reason. |
| Sign-in is blocked | The organisation may have restricted the clients. Ask the admin to check the domains. |

## Switch it off

1. VS Code: **MCP: List Servers > jira > Stop Server**, then remove the entry from `.vscode/mcp.json`.
2. Cloud agent: remove the server under **Settings > Copilot > MCP servers**, and delete the secret.
3. **Revoke the API token** in your Atlassian account. This is the step that counts.
4. Remove the three lines from the agent file.

The requirements stay as they are, and the links in `ticket` keep working.
