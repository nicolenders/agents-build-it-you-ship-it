"""The comparison of requirements with exported tickets. The exports are written by hand for the test."""

import pytest

from ticket_check import differences, read_tickets
from trees import MemoryTree

FOLDER = "spec/requirements/REQ-007-record-kpi-result"
TREE = MemoryTree({
    f"{FOLDER}/requirement.md": "---\nid: REQ-007\ntitle: Record a result\ntopic: K\npersonal_data:\n  processed: false\n"
    "ticket:\n  key: DEMO-7\n  url: https://example.com/DEMO-7\n  imported: '2027-01-01'\n---\n\n"
    "- **REQ-007-AC1** A lead can save\n  one value.\n- **REQ-007-AC2** A viewer cannot.\n",
    f"{FOLDER}/acceptance.feature": "Feature: F\n",
    "spec/requirements/REQ-008-other/requirement.md": "---\nid: REQ-008\ntitle: No ticket\ntopic: K\npersonal_data:\n  processed: false\n---\n",
})
JIRA = '\ufeffIssue key,Summary,Description\nDEMO-7,Record a result,"* A lead can save one value.\n* A viewer cannot."\n'
AZURE = 'ID,Title,Acceptance Criteria\nDEMO-7,Record a result,"<ul><li>A lead can <b>save</b> one value.</li><li>A viewer cannot.</li></ul>"\n'


@pytest.mark.parametrize("export", [JIRA, AZURE])
def test_equal_tickets(export):
    assert differences(TREE, read_tickets(export)) == (1, [])


@pytest.mark.parametrize(("export", "message"), [
    (JIRA.replace("DEMO-7", "DEMO-8"), "not in the file"),
    (JIRA.replace("Record a result", "Save a result"), 'the title is "Record a result" here and "Save a result"'),
    (JIRA.replace("one value", "two values"), "the text of REQ-007-AC1"),
])
def test_differences(export, message):
    found = differences(TREE, read_tickets(export))[1]
    assert len(found) == 1 and message in found[0]


@pytest.mark.parametrize("export", ["", "Issue key,Status\nDEMO-7,Done\n", "ID,Title\n7,T\n"])
def test_wrong_file(export):
    with pytest.raises(ValueError, match="needs"):
        read_tickets(export)
