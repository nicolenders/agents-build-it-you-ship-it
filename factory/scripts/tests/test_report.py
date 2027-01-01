"""The data and the pages of the status report."""

import json

import pytest

from report import TEXTS, Report
from report_data import collect
from trees import MemoryTree

REQ = "spec/requirements/REQ-007-record-kpi-result"
SPEC = {
    f"{REQ}/requirement.md": "---\nid: REQ-007\ntitle: Save <b>results</b>\ntopic: Key figures\npersonal_data:\n  processed: false\n---\n\n- **REQ-007-AC1** A lead can save.\n",
    f"{REQ}/acceptance.feature": "Feature: F\n\n  @REQ-007-AC1\n  Scenario: S\n    Given a lead\n",
}
PROJECT = {
    "project/plan.yml": "phases:\n  - name: Build\n    planned: {start: '2027-01-01', end: '2027-01-10'}\n    actual: {start: '2027-01-02'}\n"
    "milestones:\n  - name: Later\n    planned: '2027-02-20'\n  - name: Sooner\n    planned: '2027-02-10'\n",
    "project/risks.yml": "risks:\n  - {id: R-01, title: Late, probability: high, impact: medium}\n  - {id: R-02, title: Small, probability: low, impact: low}\n"
    "  - {id: R-03, title: Gone, probability: high, impact: high, done: '2027-01-02'}\n  - {id: R-04, title: Unknown}\n",
    "project/open-points.yml": "open_points:\n  - {id: O-01, title: Old, due: '2027-01-14'}\n  - {id: O-02, title: Today, due: '2027-01-15'}\n  - {id: O-03, title: Undated}\n",
    "project/decisions-needed.yml": "decisions: []\n",
}
ASSESSMENT = {"light": "red", "reason": "Too <late>.", "top_risks": ["R-01"]}


def data(files: dict, day: str = "2027-01-15") -> dict:
    return collect(MemoryTree(files), set(), day, "abc1234")


def figures(files: dict) -> dict:
    return {name: item["value"] for name, item in data(files)["figures"].items()}


def page(files: dict, assessment=ASSESSMENT, language="en") -> str:
    return Report(data(files), assessment, language).html("")


def test_numbers_come_from_the_repository():
    assert figures(SPEC | PROJECT) == {"built": 1, "criteria": 1, "released": 0, "high_risks": 1, "open_points": 3, "overdue": 1}


def test_missing_files_are_no_data():
    found = figures(SPEC)
    assert (found["built"], found["high_risks"], found["open_points"], found["overdue"]) == (1, None, None, None)
    html = page(SPEC, None)
    assert "Overall: no data" in html
    assert html.count('class="page"') == 5


def test_a_wrong_file_is_an_error():
    with pytest.raises(ValueError, match=r"project/risks\.yml"):
        data(SPEC | {"project/risks.yml": "risks:\n  - {id: R-01, title: Late, probability: huge}\n"})


def test_change_since_the_last_report():
    last = data(SPEC | PROJECT, "2027-01-08")
    last["figures"]["open_points"]["value"] = 5
    last["figures"]["criteria"]["total"] = 3
    files = SPEC | PROJECT | {"reports/status/2027-01-08/data.json": json.dumps(last), "reports/status/2027-01-22/data.json": "{}"}
    assert data(files)["previous"] == "2027-01-08"
    html = page(files)
    assert "-2 since 8 Jan 2027" in html
    assert "no change since 8 Jan 2027" in html
    assert "1 of 3 on 8 Jan 2027" in html


def test_text_is_escaped_and_the_light_has_a_word():
    html = page(SPEC | PROJECT)
    assert "Save &lt;b&gt;results" in html and "Too &lt;late&gt;." in html
    assert "✕ Red" in html
    assert "first report" in html


def test_the_next_milestone_is_the_earliest_open_one():
    overview = Report(data(SPEC | PROJECT), ASSESSMENT, "en").overview()
    assert "Sooner" in overview and "Later" not in overview


def test_overdue_has_a_word():
    assert Report(data(SPEC | PROJECT), ASSESSMENT, "en").points().count("! overdue") == 1


def test_german():
    assert TEXTS["en"].keys() == TEXTS["de"].keys()
    html = page(SPEC | PROJECT, language="de")
    assert "✕ Rot" in html and "Überblick" in html and "15.01.2027" in html
