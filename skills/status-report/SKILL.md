---
name: status-report
description: Collect project data from the repository and assess it for a status report. Use it only when a person asks for a report.
---

# Status report

The numbers come from a script. You write only the assessment.

1. Ask the person what has changed in `project/*.yml`, and update these files. Keep finished entries and give them a `done` date.
2. Collect the data: `python factory/scripts/report_data.py <YYYY-MM-DD>`. Do not collect numbers by hand. The script finds the last report and compares.
3. Write `reports/status/<YYYY-MM-DD>/assessment.yml`:

   ```yaml
   light: yellow            # green, yellow or red
   reason: One sentence with at most 160 characters.
   top_risks: [R-01, R-04]  # at most three open risks from project/risks.yml
   ```

4. Build the pages: `python factory/scripts/report.py <YYYY-MM-DD>`. Add `--language de` for German.
5. Export and check them: `node factory/scripts/export_report.mjs reports/status/<YYYY-MM-DD>/index.html`. If a page reports content that does not fit, shorten the text. Look at every image.

The next milestone and the decisions come from the files in `project/`.

Rules:

- Every number names its source.
- Missing data is shown as "no data". Never estimate, round up or beautify.
- Green needs evidence, just like red.
- Colour is never the only signal. Add the word.
- Report on activities and requirements, never on the performance of a person.
- English by default, German on request.
