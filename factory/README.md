# Factory

The machinery behind the agents. It is separate from the product in `src/`.

| Path | Content | State |
|---|---|---|
| `scripts/` | Python scripts with their tests | Contrast check available, others planned for phase 2 |
| `ownership.yml` | Which agent may change which paths | Planned for phase 2 |
| `impact-matrix.yml` | Which change affects which agents | Planned for phase 2 |
| `schemas/` | JSON schemas, for example for work records | Planned for phase 2 |
| `records/` | Work records without a requirement | Planned for phase 2 |
| `known-findings.yml` | Documented exceptions, each with a finding ID | Planned for phase 2 |
| `evals/` | Example tasks that test the agents | Planned for phase 3 |

## Run the tests

```bash
python -m venv .venv
source .venv/bin/activate   # Windows PowerShell: .venv\Scripts\Activate.ps1
pip install -r factory/requirements-dev.txt
pytest -c factory/pytest.ini
```
