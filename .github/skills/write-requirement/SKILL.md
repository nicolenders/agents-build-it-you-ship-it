---
name: write-requirement
description: Write or change a requirement with acceptance criteria and user tests. Use it for every file in spec/requirements.
---

# Write a requirement

One requirement describes one thing a user can do. If you need "and" in the title, write two.

1. Take the next free number from `spec/STATUS.md` and open pull requests. Never reuse a number.
2. Create `spec/requirements/REQ-<nnn>-<short-title>/` with the two files below.
3. Use the terms from `spec/glossary.md`.
4. Regenerate the status: `python factory/scripts/status.py`.

## requirement.md

```markdown
---
id: REQ-007
title: Record a monthly KPI result
topic: Key figures
personal_data:
  processed: true
  data: [name of the person who saved the result]
  purpose: Show who can answer questions about a value
  retention: open
---

# REQ-007 Record a monthly KPI result

## User story

As a **lead**, I want to ..., so that ...

## Context

Why now, and what happens today.

## Scope

## Out of scope

## Acceptance criteria

- **REQ-007-AC1** One observable result that a test can prove.

## Open questions

- Question, and who can answer it. Write "none" if there are none.
```

If no personal data is processed, write only `processed: false`. Legal questions stay open until a person answers them.

## acceptance.feature

```gherkin
Feature: Record a monthly KPI result

  @REQ-007-AC1 @pending
  Scenario: A lead saves a result
    Given a lead has opened a key figure
    When they save 72 for January 2027
    Then the key figure shows 72 for January 2027
```

- Describe what the user sees, not how the code works.
- Tag every scenario with its criterion. Every criterion has at least one scenario.
- Cover the normal case and at least one error case. Add both languages where text matters.
- New scenarios carry `@pending`. The frontend developer removes the tag when the steps exist.
