---
id: REQ-006
title: Define key figures
topic: Key figures
personal_data:
  processed: false
origin: setup-example
---

# REQ-006 Define key figures

## User story

As a **lead**, I want to define what we measure for an activity, so that we can show what it brings.

## Context

Without a baseline and a target, a value says nothing.

## Scope

- Name, unit, baseline and target
- A key figure belongs to one activity

## Out of scope

- Calculated key figures
- Key figures about single people or rankings of people

## Acceptance criteria

- **REQ-006-AC1** A lead can add a key figure with name, unit, baseline and target to an activity.
- **REQ-006-AC2** A key figure without a unit, or with the same baseline and target, is rejected with a message at the field.
- **REQ-006-AC3** A contributor can read key figures, but cannot define them. The API rejects the attempt.

## Open questions

none
