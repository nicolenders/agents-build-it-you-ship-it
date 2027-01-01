# Specification

`spec/` describes what the product should do and why. What is on `main` is approved. What is not on `main` does not exist for the next agent.

## Numbering

- Requirements are numbered `REQ-001`, `REQ-002` and so on. A number is never used twice.
- Acceptance criteria carry the requirement number: `REQ-007-AC1`.
- Each requirement has its own folder: `requirements/REQ-007-record-kpi-result/`.

## Files of a requirement

| File or folder | Content |
|---|---|
| `requirement.md` | User story, context, scope, out of scope, acceptance criteria |
| `acceptance.feature` | Tests from the user's point of view, written in Gherkin before the code |
| `mockups/` | Greyscale images with their source |
| `click-dummy/` | Self-contained HTML in brand colours |
| `reviews/` | Findings on security, UX and accessibility |
| `records/` | One work record per agent run |

## States

A state is derived from the repository and never typed by hand.

| State | Meaning |
|---|---|
| proposed | The requirement is only in an open pull request |
| approved | The requirement is on `main` |
| designed | A mockup or click dummy is on `main` |
| built | Every acceptance criterion has at least one active test that passed the required checks |
| released | The requirement is named in the release notes of a published version |

`python factory/scripts/status.py` generates [`STATUS.md`](STATUS.md), and a gate checks that it is correct. "Active" means that the scenario does not carry the tag `@pending`. The first requirements are planned for phase 4.
