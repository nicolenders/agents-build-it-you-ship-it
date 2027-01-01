# {{name}}

One or two sentences: what it does, and for whom.

**Current state:** there is no product yet. [`spec/STATUS.md`](spec/STATUS.md) shows where each requirement stands.

## Start it

As soon as `src/Dockerfile` exists, you need only Docker with Compose:

```bash
git clone https://github.com/{{repo}}.git
cd {{folder}}
docker compose up --build --wait
```

Then open <http://localhost:8080>.

## How it is built

Twelve GitHub Copilot agents each do one job, from the wish to the release notes. Every agent ends its work with a pull request, checks look at it, and a person decides whether it goes on.

| I want to | Go to |
|---|---|
| Ask for something | **Issues > New issue > Wish** |
| Do the next step of a new project | [`docs/factory/START.md`](docs/factory/START.md) |
| Know the rules for agents and people | [`AGENTS.md`](AGENTS.md) |
| See what is planned and built | [`spec/`](spec/README.md) |
| Understand a red check | [`docs/factory/GATES.md`](docs/factory/GATES.md) |
| Change the code | [`docs/developer/`](docs/developer/README.md), [`src/`](src/README.md) |
| Run it | [`docs/admin/`](docs/admin/README.md), [`infra/`](infra/README.md) |
| Use it | [English](docs/user/en/README.md), [Deutsch](docs/user/de/README.md) |

## Licence

No licence has been chosen for this product yet. The factory comes from [a template](https://github.com/nicolenders/agents-build-it-you-ship-it) under the [MIT licence](factory/LICENSE).
