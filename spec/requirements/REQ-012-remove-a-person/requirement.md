---
id: REQ-012
title: Remove a person who has left
topic: Responsibilities
personal_data:
  processed: true
  data:
  - names of people who have left
  purpose: Find and remove the name
  retention: open
origin: setup-example
---

# REQ-012 Remove a person who has left

## User story

As a **lead**, I want to remove the name of a person who has left the project, so that we do not keep personal data longer than needed.

## Context

Names appear in activities and next to recorded values. Values have to stay when the name goes.

## Scope

- Replacing the name with "Former member" everywhere

## Out of scope

- Deleting activities or values of that person
- Deciding when a name has to be removed

## Acceptance criteria

- **REQ-012-AC1** A lead can remove a person, and the application shows "Former member" in all places where the name was.
- **REQ-012-AC2** A person who is still accountable for an activity cannot be removed before somebody else is accountable.
- **REQ-012-AC3** Recorded values stay unchanged.

## Open questions

- After which time does a name have to be removed? The person responsible for data protection has to answer this.
