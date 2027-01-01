"""The check of release notes, with good and bad examples."""

import pytest

from release import problems, versions
from trees import MemoryTree

REQ = "spec/requirements/REQ-007-record-kpi-result"
NOTES = "# Version 1.2.0\n\nA sentence.\n\n## New\n\n- You record a result. (REQ-007)\n- Faster.\n"
GOOD = {
    f"{REQ}/requirement.md": "---\nid: REQ-007\ntitle: T\ntopic: K\npersonal_data:\n  processed: false\n---\n\n- **REQ-007-AC1** A lead can save.\n",
    f"{REQ}/acceptance.feature": "Feature: F\n\n  @REQ-007-AC1\n  Scenario: S\n    Given a lead\n",
    "docs/releases/README.md": "no version",
    "docs/releases/1.2.0.en.md": NOTES,
    "docs/releases/1.2.0.de.md": "# Version 1.2.0\n\nEin Satz.\n\n## Neu\n\n- Du erfasst ein Ergebnis. (REQ-007)\n- Schneller.\n",
    "CHANGELOG.md": "# Changelog\n\n## 1.2.0\n",
}


def check(changes: dict[str, str | None], version: str = "1.2.0") -> str:
    files = {path: text for path, text in {**GOOD, **changes}.items() if text is not None}
    return "\n".join(problems(MemoryTree(files), version))


def test_good_notes_pass():
    assert check({}) == ""
    assert versions(MemoryTree(GOOD)) == ["1.2.0"]


@pytest.mark.parametrize(("changes", "version", "message"), [
    ({}, "v1.2.0", "is not a version"),
    ({}, "1.2.0; rm -rf /", "is not a version"),
    ({"docs/releases/1.2.0.de.md": None}, "1.2.0", "de.md is missing"),
    ({"docs/releases/1.2.0.en.md": NOTES.replace("1.2.0", "1.1.0")}, "1.2.0", "has to start with"),
    ({"docs/releases/1.2.0.en.md": NOTES.replace("- Faster.", "")}, "1.2.0", "two languages differ"),
    ({"docs/releases/1.2.0.en.md": NOTES.replace("REQ-007", "REQ-008")}, "1.2.0", "REQ-008 is in the release notes, but it is not built"),
    ({"docs/releases/1.2.0.en.md": NOTES.replace("- Faster", "### Faster")}, "1.2.0", "does not show"),
    ({f"{REQ}/acceptance.feature": "Feature: F\n\n  @REQ-007-AC1 @pending\n  Scenario: S\n    Given a lead\n"}, "1.2.0", "it is not built"),
    ({"CHANGELOG.md": "# Changelog\n"}, "1.2.0", "CHANGELOG.md has no section"),
])
def test_bad_notes_are_explained(changes, version, message):
    assert message in check(changes, version)
