# Project data

Input for the [status report](../reports/README.md). People keep these files up to date, or the project lead agent does it with facts that a person gives it.

| File | Content | State |
|---|---|---|
| `plan.yml` | Phases and milestones, each with planned and actual dates | Create it when you have a plan |
| `risks.yml` | Risks with probability, impact, measure, owner and due date | Create it with the first risk |
| [`open-points.yml`](open-points.yml) | Questions and tasks that are not finished | Starts with the steps of a new project |
| [`decisions-needed.yml`](decisions-needed.yml) | Decisions that somebody has to make | Starts with the decisions of a new project |

- Leave out what nobody knows. The report then says "no data". This is also true for a whole file.
- Do not delete finished entries. Add `done: '2027-01-29'`, and the report leaves them out.
- The owner is a role, not a name.

## Form of the two missing files

```yaml
# plan.yml
phases:
  - name: First version
    planned: { start: '2027-02-01', end: '2027-02-26' }
    actual: { start: '2027-02-01' }      # a fact, leave it out before the start
milestones:
  - name: First release 0.1.0
    planned: '2027-02-26'
```

```yaml
# risks.yml
risks:
  - id: R-01
    title: Nobody can sign in to production
    probability: high                    # low, medium or high
    impact: high
    measure: Decide on the sign-in before the first deployment
    owner: software-architect
    due: '2027-02-12'
```

[`project-data.schema.json`](../factory/schemas/project-data.schema.json) describes all fields, and the report stops if a file breaks it.
