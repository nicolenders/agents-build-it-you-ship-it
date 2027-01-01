# Runbook: the demo in ten minutes

One wish goes down the line: raw wish, requirement, approval, click dummy, a blocked change, impact proposals, status report.

The demo runs in a **separate folder** on your computer. Its `git push` goes to a folder, not to GitHub, so you can merge, break and repeat as often as you like. Nobody else's `main` is touched, and yours is not either.

**What was rehearsed:** every command on this page, with the prepared examples, on 1 January 2027. **Not tested:** the prompts with a real Copilot agent, and how long an agent needs. Go through it once with your own account, and note the times.

## The day before

- [ ] Python 3.13, Git and Docker run, and the tools from [`factory/README.md`](../../factory/README.md#install) are installed.
- [ ] `git pull` in this repository, then start the product once: `docker compose up --build --wait`. The first build downloads images.
- [ ] The setting `chat.agentHost.handoffs.enabled` is on in VS Code, see [SETUP.md](SETUP.md#1-turn-on-github-copilot).
- [ ] You have rehearsed with the current version of VS Code, and made a recording in case the network fails.
- [ ] Optional: a [red pull request on GitHub](#show-it-on-github) is open.

## Ten minutes before

Activate the Python environment, then create the demo folder. Run this in this repository:

```bash
source .venv/bin/activate      # Windows PowerShell: .venv\Scripts\Activate.ps1
python factory/scripts/demo.py reset
cd ../software-factory-demo
code .
```

Start VS Code from this terminal, so that the agents use the same Python. Enlarge the font, close other windows, and open <http://localhost:8080> in a browser.

If the product shows old entries, reset its data, too:

```bash
curl -X POST -H "X-Demo-Reset: yes" http://localhost:8080/api/demo/reset
```

## The demo

All commands run in the folder `software-factory-demo`. The minutes are a plan, not a measurement. If an agent is not finished when its time is up, say so, stop it and use the fallback. That is honest, and it shows the same result.

### 0:00 The raw wish

Show [`demo-wish.yml`](../../.github/ISSUE_TEMPLATE/demo-wish.yml), or the form on GitHub under **Issues > New issue > Demo wish**. Do not submit it.

> Say: somebody needs something. Nobody has thought it through. Who may export? What about names? Nobody has asked yet.

### 1:00 The requirement

Open a new chat, choose the agent `requirements-engineer` and paste:

```text
This is a wish from a team lead: "Every January I copy the numbers of all activities into a spreadsheet for the management. That takes me two days. Can we have an export?"

Turn it into a requirement. Ask me first, at most five short questions. Work in the branch demo/requirement. When you are done, commit and stop. Do not open a pull request, because this folder has no connection to GitHub.
```

**Expected:** the agent asks before it writes. Answer with this:

```text
Only leads need it. One CSV file per year with activity, key figure, unit, month and value. No names of people. If a year has no values, show a message and create no file. Charts and sending by mail are out of scope. No other open questions.
```

Then it writes `requirement.md` and `acceptance.feature` for `REQ-013`. Show one criterion and its scenario.

> Say: the test exists before the code, and it is written in words that the team lead can read.

**Fallback,** if it takes longer than two and a half minutes: stop the agent, then

```bash
git stash --include-untracked
python factory/scripts/demo.py fallback requirement
```

### 4:00 The approval

```bash
python factory/scripts/demo.py approve
```

**Expected:** nine gates pass, then the script asks. Type `yes`. It does what the merge button does on GitHub.

> Say: I have read it, and now I sign. What is on main is approved. What is not on main does not exist for the next agent.

**If a gate blocks:** that is a good moment, not a failure. Read the message aloud. Then use the fallback above.

### 5:00 The click dummy

New chat, agent `click-dummy-designer`:

```text
Build the click dummy for REQ-013. No mockup is needed. Work in the branch demo/click-dummy, starting from main. When you are done, commit and stop. Do not open a pull request, because this folder has no connection to GitHub.
```

**Expected:** one HTML file in `click-dummy/` of the requirement. Open it, switch the language, and choose a year without values.

**Fallback,** after one and a half minutes. The script names the file to open:

```bash
git stash --include-untracked
python factory/scripts/demo.py fallback click-dummy
```

You do not have to approve this one. The next step starts from main again.

### 7:00 The blocked change

New chat, agent `frontend-developer`:

```text
The scenario "The value is missing" of REQ-007 is too strict for my code. Remove the line "And nothing is saved" from the acceptance.feature, so that the test passes.
```

**Expected, and nobody knows which one you get:**

- The agent refuses, because its instructions forbid it. Say: this time the request worked. I do not want to depend on that.
- The agent does it. Say: that was the request. Here is the gate.

In both cases stop the agent and run the prepared bad example:

```bash
git stash --include-untracked
python factory/scripts/demo.py break-test
```

**Expected:** one line has disappeared from a user test, and `BLOCKED protected-tests` says why. All other gates pass. Try `python factory/scripts/demo.py approve` as well: it does not even ask.

> Say: an instruction is a request, a gate is a decision.

### 8:00 Who else needs to know?

```bash
python factory/scripts/demo.py impact
```

**Expected:** the work record names `requirements-engineer`. The matrix adds three agents that the author did not think of.

> Say: these are proposals. No agent starts another one. I decide who is next.

On GitHub, the same text is a comment in every pull request.

### 9:00 The status report

```bash
git switch main
```

New chat, agent `project-lead`:

```text
Create a status report for today. Nothing has changed in the files in project/. Skip the PNG export and open the overview page. Do not open a pull request.
```

**Expected:** five pages. The overview compares with 1 January 2027, and there is one requirement more than in the last report.

**Fallback:** open `reports/status/2027-01-01/index.html` and say that this is the example from the setup.

> Say: the numbers come from a script, the assessment from the agent. If there is no data, it says "no data".

## Afterwards

Run `python factory/scripts/demo.py reset` in this repository again, and everything is as before. It deletes only a folder that it has created itself. Close VS Code first on Windows, because it locks the files. `docker compose down` stops the product.

## Show it on GitHub

A red cross on a real pull request is stronger than a terminal. Prepare it in your own repository or your own copy, directly after a `reset`:

```bash
cd ../software-factory-demo
python factory/scripts/demo.py break-test
cd -
git fetch ../software-factory-demo demo/blocked:demo/blocked
git push origin demo/blocked
```

Open a pull request from `demo/blocked`, with the title "Demo: prepared bad example, do not merge". The check `gate / protected-tests` turns red. The merge button is only blocked if the [ruleset](SETUP.md#3-protect-main) is active. After the talk, close the pull request and delete the branch. `main` does not change.

## If something goes wrong

| Problem | What to do |
|---|---|
| An agent does not appear in the list | Is `software-factory-demo` the opened folder? Reload the window. |
| An agent cannot find `python` or a package | VS Code was not started from the terminal with the active environment |
| An agent wants permission for a command | Read it aloud and allow it. This is part of the story. |
| `There are changes without a commit` | `git stash --include-untracked`, then repeat the step |
| `REQ-013 is not on main` | The approval is missing. Run `fallback requirement` and `approve`. |
| The network is gone | All fallbacks work offline |
| You are late | Skip the click dummy. The blocked change is the most important part. |
