---
id: ADR-001
title: One API and one web application
status: accepted
date: '2027-01-01'
requirements:
- REQ-002
- REQ-007
- REQ-009
origin: setup-example
---

# ADR-001 One API and one web application

## Context

A small tool with few functions, built and changed by a small team and its agents. The technology is given: React with TypeScript, and C# on .NET. Agents for frontend and backend work in separate folders and pull requests.

## Options

| Option | Advantages | Disadvantages | Cost drivers | How to reverse it |
|---|---|---|---|---|
| One API and one separate web application | Clear contract between two agents, both parts can be tested alone, few moving parts | Two builds, and the contract has to be kept in step | Two containers or one container and static files | Split a module out of the API later |
| One service per topic (activities, key figures, people) | Each part can be released alone | Network calls, several databases and more operation than the tool is worth | Operation and monitoring per service | Hard to merge back |
| Pages rendered by the server in one application | One build, no API contract | Does not fit the given React frontend, and both agents would work in the same files | One container | Rewrite the frontend |

## Decision

One API and one web application. Inside the API, each topic has its own folder and does not read the tables of another topic directly.

The size of the tool decides. Nothing in the requirements needs independent releases.

## Consequences

- Easier: one database, one deployment, one place for permissions.
- Harder: a change of the contract needs two pull requests. The API part comes first.
- To do now: publish the contract as an OpenAPI document, and check in a test that the frontend uses it.
