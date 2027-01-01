# Jira and Azure DevOps

Many teams already keep their requirements in a tool. These guides connect one of them, so that an agent can read a ticket instead of copied text.

- [Jira](jira/README.md)
- [Azure DevOps](azure-devops/README.md)

**Nothing is connected.** The repository works without either tool, and the configuration files end in `.example.json` or `.example.yml`, so no program loads them.

## Decide on one source of truth

If a requirement lives in two places, somebody has to say which one counts. There are two modes. Choose one for the whole repository.

| | Mode A: the repository leads | Mode B: the tool leads |
|---|---|---|
| The truth | `spec/` on `main` | The ticket |
| The ticket contains | A link to the requirement and the state | Everything |
| A change starts | With a pull request | In the ticket, then an agent imports it with a pull request |
| Approval | The merge | The merge. An import that nobody has merged does not count. |
| Good for | Demos, small teams, strict traceability | Organisations where the business side works in the tool |

**Use mode A for the demo.** There is one place to look at, and it works when the network does not.

There is no silent synchronisation in two directions. It would change approved requirements without a person who decides.

## The link

Both modes use the same field in the frontmatter of `requirement.md`. The gate `traceability` checks its form:

```yaml
ticket:
  key: DEMO-7                                # Azure DevOps: '1234', with quotes
  url: https://example.atlassian.net/browse/DEMO-7
  imported: '2027-01-29'                     # only in mode B
```

Name the key in the title or the text of the pull request, too.

## Find differences

Export the tickets as CSV from your tool, then compare:

```bash
python factory/scripts/ticket_check.py tickets.csv
```

The script compares the title, and looks for the text of each acceptance criterion in the ticket. It ignores formatting, upper and lower case and punctuation. It only reports and changes nothing. In mode B, run it before you plan a release. It is not a gate, because GitHub cannot see your tickets.

The export needs these columns:

| | Jira | Azure DevOps |
|---|---|---|
| Key | `Issue key` | `ID` |
| Title | `Summary` | `Title` |
| Criteria | `Description`, or a field of your own named `Acceptance Criteria` | `Acceptance Criteria` |

The CSV can contain names and internal information. Keep it out of the repository.

## What was tested

| Part | State |
|---|---|
| `ticket_check.py` | Tested with CSV files that were written by hand, not with a real export |
| Names of the Azure DevOps tools | Read from version 2.11.1 of `@azure-devops/mcp`, started without an account |
| Sign-in, reading tickets, cloud agent, CSV export | **Not tested.** This needs an account. The steps follow the official documentation, read on 1 January 2027. |
