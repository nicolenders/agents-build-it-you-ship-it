# Start a project

From this template to the first requirement. The steps need Git, Python 3.13 and a GitHub account, and a GitHub Copilot plan for the agents.

## 1. Create your repository

Create an empty repository on GitHub, without a README or a licence. Then copy the template. The history starts new, so nothing of the template's past is in your project.

```bash
git clone --branch software-factory-template --single-branch --no-tags https://github.com/nicolenders/agents-build-it-you-ship-it.git my-product
cd my-product
git remote remove origin
git checkout --orphan main
git branch -D software-factory-template
```

## 2. Give it a name

```bash
python factory/setup/new_project.py --name "My Product" --repo OWNER/REPO
```

The script writes the name and the owner into the files below and then removes itself. It needs no installed packages and changes nothing on GitHub. If the repository belongs to an organisation, add `--owner YOUR-LOGIN`, because an organisation cannot be a code owner.

| File | Change |
|---|---|
| `README.md` | Becomes the README of your product |
| `.github/CODEOWNERS` | Your login |
| `compose.yaml`, `infra/main.bicepparam` | A short name made from the name of the product |
| `LICENSE` | Moves to `factory/LICENSE`, because it covers the factory and not your product |

## 3. Push it

```bash
git add --all
git commit -m "Start from the software factory template"
git remote add origin https://github.com/OWNER/REPO.git
git push -u origin main
```

Open **Actions** and wait until the two workflows CI and Infrastructure are green. From now on, every change is a pull request.

## 4. Protect main and turn on Copilot

Follow [SETUP.md](SETUP.md). Without the ruleset, a red gate is only a hint. All required checks also run without a product, so you can turn it on now.

## 5. Say what is fixed

A person does this in the first pull request, with a work record `factory/records/001-human.yml` (the [form](../../.github/skills/work-record/SKILL.md)):

- Answer what you know in [`spec/constraints.md`](../../spec/constraints.md). Leave the rest open, the architect will ask.
- Replace the placeholder [brand](../../brand/README.md).
- Check the [folders](../../AGENTS.md#folder-ownership) and rules in `AGENTS.md`.

## 6. Send the first wish down the line

One pull request for each step, and you merge before you start the next agent:

| Step | Agent | You say |
|---|---|---|
| 1 | `requirements-engineer` | Your wish, in one sentence |
| 2 | `mockup-designer`, then `click-dummy-designer` | Draw REQ-001 |
| 3 | `software-architect` | Which decisions does REQ-001 need? |
| 4 | `backend-developer` | Build the API for the first criterion of REQ-001 |
| 5 | `devops-engineer` | Write `src/Dockerfile`, so that the product starts with Docker Compose |
| 6 | `frontend-developer` | Build the screen for REQ-001 |
| 7 | `security-specialist`, `ux-ui-specialist`, `accessibility-specialist` | Review REQ-001 |
| 8 | `devops-engineer` | Fill in `infra/tests/product.sh` |
| 9 | `documentation-writer` | Describe REQ-001 and prepare the notes for 0.1.0 |

Start with something small. The first feature also builds the foundation, so its pull requests will be larger than the later ones.

## Use another stack

The stack is a proposal. Most of the factory does not know it: requirements, work records, designs, reviews and the status report work with any product. If your software architect decides for something else, a person changes these places in one pull request:

| Place | What it assumes |
|---|---|
| `backend-developer.agent.md`, `frontend-developer.agent.md`, `devops-engineer.agent.md` in `.github/agents/` | C#, PostgreSQL, React, TypeScript, Bicep |
| `CODE`, `NOT_CODE`, `TEST_FILES` and `LOCALES` in `factory/scripts/gates.py` | Where code, tests and texts are |
| `factory/ownership.yml`, `factory/impact-matrix.yml` and the table in `AGENTS.md` | Folders |
| `.github/workflows/ci.yml` and `copilot-setup-steps.yml` | Commands to build and test |
| `compose.yaml`, `infra/` | PostgreSQL, Azure Container Apps |

For a third language, or only one, change the gate `languages`, `release.py` and the rules in `AGENTS.md`.

## Get improvements of the template

There is no automatic update. Your repository has its own history, so copy the files you want from a newer version of the template, in a pull request.
