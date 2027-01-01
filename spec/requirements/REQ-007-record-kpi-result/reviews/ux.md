---
origin: setup-example
---

# UX review of REQ-007

Done during the setup with Claude Code in Chromium, at 1,100 and 360 pixels, in English and German. It is an example of the format, not a run of `ux-ui-specialist`. No user has tried it.

## Findings

| ID | Severity | Location | Evidence | Recommendation | Who |
|---|---|---|---|---|---|
| UX-001 | moderate | Field "Result" | `1,234` in English, or `1.234` in German, only leads to "Enter a number". The person has entered a number and does not learn what is wrong. | Show an example below the field, such as "for example 1234.5". | `frontend-developer` |
| UX-002 | minor | Message "Result saved" | The message names neither month nor value. After a correction of an older month, the person has to search the table. | Name both, for example "72 % saved for January 2027". Needs a change of the scenario. | `requirements-engineer` |
| UX-003 | minor | Field "Month" | The next month can be chosen and is then rejected. This follows the scenario of REQ-007-AC3. | Ask users whether they would miss the month or the message. | `requirements-engineer` |

## Checked without a finding

- This month is selected in advance, so the normal case needs one number and one button.
- The question before replacing names both values, and the button says "Keep 72 %" instead of "Cancel".
- Terms match the [glossary](../../../glossary.md) and the [click dummy](../click-dummy/record-result.html).

## Not checked

- A test with real users
- Very long names and units
