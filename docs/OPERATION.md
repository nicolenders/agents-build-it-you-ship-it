# Operate the factory

`factory` stands for `dotnet run --project src/Factory.Cli --`.

## Change an agent

1. Change its file in [`agents/`](../agents), a skill, or [`line.yml`](../line.yml).
2. Run the tests, and the [example tasks](../evals/README.md) of this agent.
3. Run `factory deploy`. Every agent gets a new version. Chats that are open stay with their files.

To go back, check out the older commit and run `factory deploy` again.

The rules for the product are not in the image. Agents read `AGENTS.md`, `ownership.yml` and the gates from `main` of the product repository.

## Let the line move on by itself

```bash
factory auto on
factory auto off
```

This creates a routine in Foundry. Every 15 minutes it asks the line manager to start the next station of every requirement whose last pull request is merged. It starts nothing while three agents have open work. Every look uses some tokens, also if nothing has changed.

## If something does not move

| What you see | What to do |
|---|---|
| "works, or has stopped without a pull request" for a long time | Ask the line manager to continue the station. The agent starts again on its branch. Files that it had not pushed are lost. |
| A check is red | Tell the line manager. The agent reads the log of the failed step. |
| The result is useless | Abandon the pull request with a comment, then write "go on". The agent starts a second try on a new branch. |
| A review asks for a repair | Decide, and name the agent: "Send REQ-001 back to the backend developer because of finding 2" |
| An agent does not answer | Look at its logs in Foundry, and at the traces in Application Insights |

## Costs

Check the prices before you deploy. They change, and they differ between regions.

| What | When it costs |
|---|---|
| Model | Per token, only while an agent works. This is usually the largest part. |
| Container of an agent | Per second while a chat is active, and for five minutes after that. Nothing while it sleeps. |
| Container registry (Basic) | Every day |
| Log Analytics and Application Insights | Per amount of data |
| Plan Basic in Azure DevOps | Per member and month after the first five. With 13 agents and you, that is nine. The [fallback](SIGN-IN.md#the-fallback) needs only one member. |
| Pipelines | The free minutes of a private project may be enough at the beginning. A run takes several minutes and starts again with every push. |

Nobody has measured what a requirement costs. Start with one small wish, then look at Cost Management in Azure. Set a budget with an alert there.

## Who may use the agents

Everybody with a role that may use agents in the Foundry project can chat with them, and so start work in Azure DevOps. Give this role only to people who should do that. Nobody gets the right to merge this way.

## Remove it

```bash
factory remove
```

This deletes the agents with their chats, and takes their membership in Azure DevOps away. It asks for the name of the project first. The product repository stays. The command lists the resources in Azure that are left, and you delete them yourself, because the resource group may contain other things.

If automatic mode is on, run `factory auto off` first.

## Develop the factory

```bash
dotnet build
uv venv --python 3.13 .venv
uv pip install --python .venv --require-hashes -r template/factory/requirements-dev.txt
FACTORY_TEST_PYTHON="$PWD/.venv/bin/python" dotnet test
.venv/bin/python -m pytest -c template/factory/pytest.ini template/factory/scripts/tests
```

The tests create the product repository from the last commit, so commit changes in `template/` before you run them. They need Linux or macOS.
