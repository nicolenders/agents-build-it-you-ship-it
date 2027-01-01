# {{name}}

What is this product for, and who uses it? Write two sentences here.

There is no product yet. A software factory builds it: twelve agents in Microsoft Foundry, each with one job. Every agent ends its work with a pull request in this repository, and a person decides whether it goes on.

| I want to | Go to |
|---|---|
| See what is planned, built and released | [`spec/STATUS.md`](spec/STATUS.md) |
| Review the work of an agent | [Pull requests]({{url}}/pullrequests) |
| Start, change and test the product | [`src/README.md`](src/README.md) |
| Know why a check is red | [Gates](docs/factory/GATES.md) |
| Know what is not enforced | [Limits](docs/factory/LIMITS.md) |
| Read everything else | [Documentation](docs/README.md) |

## Before the first wish

A person does this in the first pull request, with a work record `factory/records/001-human.yml`:

1. Answer what you know in [`spec/constraints.md`](spec/constraints.md). Leave the rest open, the architect will ask.
2. Replace the placeholder [brand](brand/README.md).
3. Check the rules and folders in [`AGENTS.md`](AGENTS.md).

## Work with the factory

Open your Foundry project at <https://ai.azure.com> and start a chat with the agent `line-manager`.

| You write | What happens |
|---|---|
| "I want to see which room is free" | The requirements engineer writes REQ-001 and opens a pull request |
| "Turn work item 42 into a requirement" | The same, with the text from [Azure Boards](docs/factory/WORK-ITEMS.md) |
| "Go on with REQ-001" | The next station starts, if you have merged the work of the one before |
| "I have commented on the pull request" | The same agent reads your comments and the failed checks and continues |
| "Where are we?" | You see every requirement with its stations |

1. An agent opens a pull request. Read it, and read the summary of the pipeline run.
2. If something is wrong, write a comment and tell the line manager. If you agree, approve and complete it.
3. Write "go on". The next station starts.

A draft pull request means that an agent needs an answer. Write it as a comment, tell the line manager, and the agent goes on.

## Licence

Choose a licence for your product. The factory itself is under the [MIT licence](factory/LICENSE).
