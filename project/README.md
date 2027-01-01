# Project data

Input for the [status report](../reports/README.md). People keep these files up to date, or the project lead agent does it with facts that a person gives it.

| File | Content |
|---|---|
| [`plan.yml`](plan.yml) | Phases and milestones, each with planned and actual dates |
| [`risks.yml`](risks.yml) | Risks with probability, impact, measure, owner and due date |
| [`open-points.yml`](open-points.yml) | Questions and tasks that are not finished |
| [`decisions-needed.yml`](decisions-needed.yml) | Decisions that somebody has to make |

- Leave out what nobody knows. The report then says "no data".
- Do not delete finished entries. Add `done: '2027-01-29'`, and the report leaves them out.
- The owner is a role, not a name.

The files contain `origin: setup-example`. The risks and questions are real, the dates of the plan are examples. Remove the line when the plan is yours, then the note on the report disappears.

The form of the files is described in [`project-data.schema.json`](../factory/schemas/project-data.schema.json), and the report stops if a file breaks it.
