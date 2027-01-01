---
id: REQ-013
title: Export the results of a year
topic: Key figures
personal_data:
  processed: false
origin: setup-example
---

# REQ-013 Export the results of a year

## User story

As a **lead**, I want to export the results of a year as one file, so that I do not have to copy them into a spreadsheet for the management.

## Context

Team leads copy the numbers of all activities by hand every January. That takes two days.

## Scope

- One CSV file with the monthly values of all key figures of a year
- Choosing the year

## Out of scope

- A finished presentation or a chart in the file
- Sending the file by mail
- Names of people, because the management does not need them

## Acceptance criteria

- **REQ-013-AC1** A lead can choose a year and gets a file with one row for each recorded monthly value of that year.
- **REQ-013-AC2** Each row names activity, key figure, unit, month and value. The file contains no names of people.
- **REQ-013-AC3** For a year without values, the lead sees a message and gets no file.
- **REQ-013-AC4** Only leads can export. Others see no button, and the API rejects the attempt.

## Open questions

- In which order should the columns be? The team leads can answer this. It does not change the solution.
