# Limits

## Not tested yet

Nobody has run this factory in Azure. These parts were only checked as described:

| Part | What was checked | What was not |
|---|---|---|
| Agents | The host ran with a simulated model for 60 tool calls in a row | The prompts with a real model. Nobody knows how good the results are. |
| Images | Both build and start | Running in Foundry |
| Bicep | Builds and lints without findings | A deployment |
| Publishing agents, roles, routine | The content of the requests in tests | The answers of Foundry |
| Azure DevOps | The client and the setup against a simulated server | A real organisation, and above all the [sign-in with an agent identity](SIGN-IN.md) |
| Working in a repository | Clone, ownership check, gates and push against a local Git repository | The same with Azure Repos |
| Pipelines | The YAML and shell syntax. The gates have their own tests. | A run in Azure Pipelines |
| Command on Windows | Nothing | Everything |

## What is not enforced

| Topic | Limit |
|---|---|
| Shell | Ten agents have a shell, because they build, test or run scripts. The shell gets no variables of the host, but a program in it could ask the sandbox for the identity of the agent, or read the memory of other programs of the same user. With that identity, it could push any file to its branch without the check of the host. The gate in the pipeline would still see it, and a person still has to approve. |
| Internet | The sandbox can reach the internet. An agent could download something harmful, or send the source code of your product away. Do not put secrets into the product repository. |
| Instructions in data | Work items and comments are marked as data, but a model can still be misled. The tools limit what follows from that. |
| Pipeline file | The pipeline file of a pull request comes from the pull request. Read every change in `pipelines/` before you approve. |
| Order | Somebody who chats with a single agent directly can start it out of order. The line manager then shows its branch. |
| Who pays attention | You can approve without reading. No program prevents that. |

The product repository has its own list in `docs/factory/LIMITS.md`.

## Preview parts

The hosting packages of the Microsoft Agent Framework for .NET exist only as a preview, see [`Directory.Packages.props`](../Directory.Packages.props). Hosted agents in Foundry are generally available. An update of the packages can need changes in [`Program.cs`](../src/Factory.Host/Program.cs).

## No support for

- An organisation in another tenant than the Azure subscription
- Azure DevOps Server
- A Foundry resource that only allows private network access. The factory does not create a virtual network.
- More than one product per Foundry project. Use a second clone of this branch with its own `factory.local.json`.
