---
id: ADR-002
title: The API sends codes, the frontend translates
status: accepted
date: '2027-01-01'
requirements:
- REQ-005
- REQ-007
origin: setup-example
---

# ADR-002 The API sends codes, the frontend translates

## Context

The application speaks English and German, and the language switches without a reload. Messages also come from the API, for example when a value is rejected.

## Options

| Option | Advantages | Disadvantages | Cost drivers | How to reverse it |
|---|---|---|---|---|
| The API sends error codes, the frontend translates | One place for all texts, the switch works for messages that are already visible | Every new code needs two translations | None | Add texts to the API later, the codes can stay |
| The API sends translated sentences | Other clients get readable messages | Two places for texts, visible messages stay in the old language | None | Every client has to change |

## Decision

The API sends codes such as `value.required`, with the name of the field. The frontend owns all texts in `src/web/src/locales/en.json` and `de.json`. Dates and numbers are sent in a neutral format and formatted in the browser.

## Consequences

- Easier: a gate can compare the keys of both languages.
- Harder: an unknown code needs a general message, so that the user never sees a raw code.
- To do now: a test that every code of the API has a text in both languages.
