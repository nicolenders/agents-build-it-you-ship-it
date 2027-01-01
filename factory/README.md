# Factory

The machinery behind the agents. It is separate from the product in `src/`.

| Path | Content | State |
|---|---|---|
| `scripts/` | The gates, the status generator and the pull request report, with their tests | Available |
| `ownership.yml` | Which agent may change which paths | Available |
| `impact-matrix.yml` | Which change affects which agents | Available |
| `limits.yml` | When the work limit warns | Available |
| `schemas/` | JSON schemas for work records, requirements, ADRs, known findings and project data | Available |
| `records/` | Work records without a requirement | Available |
| `known-findings.yml` | Documented exceptions, each with a finding ID | Available, one intentional finding |
| `setup/` | Ruleset for `main` and a script to create it | Available, run by hand |
| [`evals/`](evals/README.md) | Example tasks that test the agents | Available, run by hand |
| [`scripts/render_mockups.py`](scripts/render_mockups.py) | Renders the SVG source of mockups to PNG | Available |
| `scripts/report_data.py`, `report.py`, `export_report.mjs` | Collect the data of a [status report](../reports/README.md), build its pages and export them as PNG | Available |
| `scripts/demo.py`, `demo/` | Prepare and reset the [demo](../docs/factory/RUNBOOK.md) in a separate folder | Available |
| `scripts/ticket_check.py` | Compares requirements with [exported tickets](../docs/integrations/README.md#find-differences) | Available, run by hand |

## Install

You need Python 3.13 and Git.

```bash
python -m venv .venv
source .venv/bin/activate   # Windows PowerShell: .venv\Scripts\Activate.ps1
pip install --require-hashes -r factory/requirements-dev.txt
```

## Run

```bash
python factory/scripts/gates.py all       # all gates, on your last commit
python factory/scripts/status.py          # regenerate spec/STATUS.md
python factory/scripts/render_mockups.py REQ-007   # render mockups
pytest -c factory/pytest.ini              # test the scripts
```

[`GATES.md`](../docs/factory/GATES.md) explains each gate.

## Change a Python package

Change the version in `requirements.in` or `requirements-dev.in`, then update both lock files with [uv](https://docs.astral.sh/uv/):

```bash
cd factory
uv pip compile --universal --python-version 3.13 --generate-hashes requirements.in -o requirements.txt
uv pip compile --universal --python-version 3.13 --generate-hashes requirements-dev.in -o requirements-dev.txt
```
