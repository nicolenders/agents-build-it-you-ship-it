---
name: write-adr
description: Write an architecture decision record (ADR) after a person has chosen an option. Use it for every file in docs/adr.
---

# Write an ADR

An ADR records one decision that is expensive to reverse. Write it only after a person has chosen.

- File: `docs/adr/<nnn>-<short-title>.md`. Take the next free number.
- Never rewrite an accepted ADR. Write a new one, then set the old one to `status: superseded` with `superseded_by: ADR-<nnn>` and change nothing else in it.
- Regenerate the status afterwards: `python factory/scripts/status.py`.

```markdown
---
id: ADR-004
title: Store data in PostgreSQL
status: accepted
date: 2027-01-31
requirements: [REQ-007]
---

# ADR-004 Store data in PostgreSQL

## Context

The problem, and the constraints from `spec/constraints.md` that matter here.

## Options

| Option | Advantages | Disadvantages | Cost drivers | How to reverse it |
|---|---|---|---|---|

## Decision

What was chosen, by which role, and the main reason.

## Consequences

What gets easier, what gets harder, and what has to be done now.
```

Keep it to one page. Link sources for claims about products and prices, with the date you read them.
