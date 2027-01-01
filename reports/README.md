# Status reports

A report is one HTML file with five pages of 1600 × 900 pixels: overview, project plan, requirements, risks, and open points with decisions. The size fits a slide.

![Overview page of the example report: traffic light with the word "Yellow", six key figures, top risks, next milestone and decisions](status/2027-01-01/1-overview.png)

[`status/2027-01-01/`](status/2027-01-01) is an example from the setup. The numbers come from the repository, the dates of the plan are examples, and no agent was involved.

## Create one

A person starts it, never a schedule. Choose the agent `project-lead` and write: "Create a status report for today." Or do it by hand:

```bash
python factory/scripts/report_data.py 2027-01-29    # collects the numbers
# write reports/status/2027-01-29/assessment.yml, see the example
python factory/scripts/report.py 2027-01-29         # builds index.html, in German with --language de
```

The script collects and the agent assesses. So nobody has to trust an agent with numbers: each one names the file it comes from, and what is missing is shown as "no data". If there is an older report, each key figure shows the change.

## Use it in slides

Open `index.html` in a browser. It needs no network. Then choose one way:

- **Copy as PNG** or **Download PNG** above each page. Tested in Chromium. Other browsers may refuse, then use the script.
- The Snipping Tool, at 100 % zoom.
- All pages at once, which also checks that nothing is cut off:

  ```bash
  cd src/e2e && npm ci && npx playwright install chromium && cd ../..
  node factory/scripts/export_report.mjs reports/status/2027-01-29/index.html
  ```

## Good to know

- The colours come from [`brand/tokens.json`](../brand/tokens.json). The brand has no red, so "Red" is a dark field with a cross. Every light also has its word.
- In the German version, the labels are German. Titles of risks and requirements stay as somebody wrote them.
- Tables show at most seven entries and count the rest. The full list is in [`project/`](../project/README.md).
