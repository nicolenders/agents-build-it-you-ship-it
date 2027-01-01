---
name: status-report
description: Collect project data from the repository and assess it for a status report. Use it only when a person asks for a report.
---

# Status report

The numbers come from a script. You write only the assessment.

1. Collect the data with the report script that `factory/README.md` lists. If it is not listed there, stop and say that it does not exist yet. Do not collect numbers by hand.
2. Compare with the newest folder in `reports/status/`, if there is one.
3. Write the assessment: the overall traffic light with one sentence of reason, the top three risks, the next milestone and the decisions needed.
4. Save the report in `reports/status/<YYYY-MM-DD>/`.

Rules:

- Every number names its source.
- Missing data is shown as "no data". Never estimate, round up or beautify.
- Green needs evidence, just like red.
- Colour is never the only signal. Add the word.
- Report on activities and requirements, never on the performance of a person.
- English by default, German on request.
