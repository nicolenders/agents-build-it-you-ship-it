---
id: REQ-002
title: Manage activities
topic: Activities
personal_data:
  processed: false
origin: setup-example
---

# REQ-002 Manage activities

## User story

As a **contributor**, I want to create and change activities, so that everybody sees what we are doing.

## Context

An activity is a piece of work in the AI transformation. Today these are kept in several lists.

## Scope

- Title, description, stream, state, start and end date, progress in percent, links
- States: planned, active, done, stopped

## Out of scope

- Deleting an activity. Use the state "stopped" instead.
- Uploading files

## Acceptance criteria

- **REQ-002-AC1** A contributor can create an activity, and it appears in the list.
- **REQ-002-AC2** A contributor can change every field of an activity.
- **REQ-002-AC3** An activity without a title, or with an end before its start, is rejected with a message at the field, and nothing is saved.
- **REQ-002-AC4** A viewer can read an activity, but sees no button to change it.

## Open questions

none
