---
id: REQ-007
title: Record a monthly KPI result
topic: Key figures
personal_data:
  processed: true
  data:
  - name of the person who saved the value
  purpose: Show who can answer questions about a value
  retention: open
origin: setup-example
---

# REQ-007 Record a monthly KPI result

## User story

As a **lead**, I want to record the result of this month for a key figure, so that everybody sees whether we are on track.

## Context

Results are collected by mail today and reach the overview weeks later. This requirement is the example in the talk "Agents Build It. You Ship It."

## Scope

- One value per key figure and month
- Entering, seeing and correcting a value
- The name of the person who saved the value, so that questions reach the right person

## Out of scope

- Importing values from files or other systems
- A history of corrections
- Any figure about a single person, or a ranking of people

## Acceptance criteria

- **REQ-007-AC1** A lead can save a value for a key figure and a month. The key figure then shows the value, the month and a confirmation.
- **REQ-007-AC2** If the month already has a value, the lead sees the old value and has to confirm before it is replaced.
- **REQ-007-AC3** An empty value, a text or a month in the future is rejected with a message at the field, and nothing is saved.
- **REQ-007-AC4** Only leads can record a value. Others see no form, and the API rejects the attempt.
- **REQ-007-AC5** Form, messages, month and number follow the chosen language, English or German.

## Open questions

- How long may the name be kept? The person responsible for data protection has to answer this.
- Does the works council have to be involved? This is a legal question that only the organisation can answer.
