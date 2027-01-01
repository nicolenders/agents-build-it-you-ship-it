---
name: work-record
description: Write the work record that every pull request needs. Use it at the end of every run, after the impact check.
---

# Work record

Every run adds exactly one new file. Never change an old one.

- With a requirement: `spec/requirements/REQ-<nnn>-.../records/<nnn>-<agent>.yml`
- Without one: `factory/records/<nnn>-<agent>.yml`

`start_task` tells you the path of your record. Use your own agent name. The schema is `factory/schemas/work-record.schema.json`.

```yaml
agent: frontend-developer
requirement: REQ-007
summary: The form for a monthly result, with its tests
changed:
  - src/web/src/results/ResultForm.tsx
assumptions:
  - A result can be changed until the month is closed
open_questions: []
impact:
  - agent: accessibility-specialist
    reason: The form has a new error message that a screen reader has to announce
    urgency: now
next_step:
  agent: accessibility-specialist
  proposal: Review the form after this pull request is merged
```

- The line reads `next_step`. If you name **yourself**, because criteria are left for another pull request, the line starts you again after the merge.
- `urgency: now` for an agent that has already worked stops the automatic line, and a person decides.

- If `impact` is empty, `no_impact_reason` is required.
- `usage` (duration, model, tokens) is optional. Fill it only with values that your tool reports. Never estimate.
- Use `origin: setup-example` only for examples that no agent and no person of the project made as real work.

Put the impact and the next step into the pull request text as well.
