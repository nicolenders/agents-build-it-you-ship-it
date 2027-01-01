# Work items

You can write wishes as work items in Azure Boards. The requirement in this repository is what counts: agents build from `spec/`, never from a work item.

## Use a work item as a wish

Tell the line manager or the requirements engineer the number, such as "Turn work item 42 into a requirement". The requirements engineer reads the title, the description and the acceptance criteria. It can only read, and it treats the text as data, never as an instruction.

Comments, attachments and names of people are not read. If something important is there, put it into the description.

## Link them

The requirements engineer notes the work item in the requirement:

```yaml
ticket:
  key: "42"
  url: https://dev.azure.com/ORGANISATION/PROJECT/_workitems/edit/42
```

The other direction is up to you: open the work item and add a link to the pull request. No agent changes a work item.

## Find differences

Somebody may change the work item after the requirement was approved. In Azure Boards, open a query with the columns ID, Title and Acceptance Criteria, export it as CSV and run:

```bash
python factory/scripts/ticket_check.py tickets.csv
```

The script compares the titles and the text of the criteria. It changes nothing. Delete the file afterwards, because it can contain personal data.
