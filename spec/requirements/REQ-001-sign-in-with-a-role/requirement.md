---
id: REQ-001
title: Sign in with a role
topic: Access
personal_data:
  processed: true
  data:
  - name and role of the signed-in person
  purpose: Decide what the person may see and change
  retention: open
origin: setup-example
---

# REQ-001 Sign in with a role

## User story

As a **member of the project**, I want to sign in with my role, so that I see and change only what I am allowed to.

## Context

Everybody in the project may read. Changes need a role, because key figures are shown to management. ADR-003 describes the sign-in.

## Scope

- Three roles: viewer (reads), contributor (edits activities), lead (edits activities and key figures)
- A demo sign-in with invented people for local use

## Out of scope

- Managing users and roles in the application
- Sign-in with Microsoft Entra ID. ADR-003 describes it, but it is not part of this requirement.

## Acceptance criteria

- **REQ-001-AC1** A person can choose an invented person and is signed in with the role of that person.
- **REQ-001-AC2** Without a sign-in, no project data is shown.
- **REQ-001-AC3** A viewer cannot change anything. The API rejects the attempt.
- **REQ-001-AC4** The application does not start in production while the demo sign-in is switched on.

## Open questions

- How long may the name be kept? The person responsible for data protection has to answer this.
