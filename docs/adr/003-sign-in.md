---
id: ADR-003
title: Demo sign-in locally, Microsoft Entra ID in production
status: accepted
date: '2027-01-01'
requirements:
- REQ-001
origin: setup-example
---

# ADR-003 Demo sign-in locally, Microsoft Entra ID in production

## Context

Everybody who tries the example needs a sign-in without an account or a cloud subscription. A real installation needs one that the organisation already runs.

## Options

| Option | Advantages | Disadvantages | Cost drivers | How to reverse it |
|---|---|---|---|---|
| Demo sign-in locally, Microsoft Entra ID in production | Starts without an account, and production uses an existing directory with its own rules for passwords and second factor | Two ways to sign in, and the demo must never reach production | Entra ID plan of the organisation | Replace the provider, because the API only sees standard claims |
| Microsoft Entra ID everywhere | One way | Nobody can try the example without a tenant | Entra ID plan | Add a demo sign-in later |
| Own accounts with passwords | No dependency | We would have to store passwords and run resets and second factors | Operation and risk | Migrate all users |

## Decision

Locally, a page lets you choose an invented person. In production, the web application signs in with Microsoft Entra ID through OpenID Connect, and the API checks the token. Roles come from [app roles](https://learn.microsoft.com/entra/identity-platform/howto-add-app-roles-in-apps).

The API refuses to start if the demo sign-in is switched on in the environment `Production`.

## Consequences

- Easier: the quick start needs no account.
- Harder: the Entra ID part cannot be tested in this repository without a tenant. It is described, not built.
- To do now: a test that proves that the start fails.
