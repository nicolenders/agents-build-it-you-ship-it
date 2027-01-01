---
id: REQ-009
title: Filter the overview
topic: Overview
personal_data:
  processed: true
  data:
  - names of accountable people as a filter
  purpose: Find the activities somebody can answer questions about
  retention: open
origin: setup-example
---

# REQ-009 Filter the overview

## User story

As a **viewer**, I want to filter all activities, so that I find the ones I care about.

## Context

The overview is used in meetings on a projector, so it has to work without scrolling sideways.

## Scope

- Filters for stream, state and responsible person
- Filters can be combined and removed together

## Out of scope

- Saved filters
- Full-text search

## Acceptance criteria

- **REQ-009-AC1** The overview lists all activities with stream, state, progress and accountable person.
- **REQ-009-AC2** Filters for stream, state and responsible person can be combined.
- **REQ-009-AC3** If nothing matches, the overview says so and offers to remove the filters.

## Open questions

- How long may the name be kept? The person responsible for data protection has to answer this.
