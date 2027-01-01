import copy
import json
from pathlib import Path

import pytest

from contrast import DEFAULT_TOKENS, check, contrast, main

# The examples have their own colours, so that a new brand does not break them.
EXAMPLE = Path(__file__).parent / "tokens.json"
BRAND = json.loads(DEFAULT_TOKENS.read_text(encoding="utf-8"))


@pytest.fixture
def tokens():
    return json.loads(EXAMPLE.read_text(encoding="utf-8"))


def test_known_wcag_values():
    assert contrast("#000000", "#FFFFFF") == pytest.approx(21)
    assert contrast("#FFFFFF", "#FFFFFF") == pytest.approx(1)


def test_all_brand_pairs_pass():
    _, problems = check(BRAND)
    assert problems == []


def test_every_semantic_colour_is_part_of_a_pair():
    used = {name for pair in BRAND["pairs"] for name in pair.values() if isinstance(name, str)}
    assert set(BRAND["semantic"]) == used


def test_white_on_primary_violet_is_rejected(tokens):
    broken = copy.deepcopy(tokens)
    broken["semantic"]["action.background"] = "violet.500"
    _, problems = check(broken)
    assert len(problems) == 1
    assert "action.text on action.background reaches 3.66:1" in problems[0]


def test_command_fails_for_a_broken_file(tokens, tmp_path, monkeypatch, capsys):
    tokens["semantic"]["status.success.text"] = "grey.0"
    path = tmp_path / "tokens.json"
    path.write_text(json.dumps(tokens), encoding="utf-8")
    monkeypatch.setattr("sys.argv", ["contrast.py", str(path)])
    assert main() == 1
    assert "status.success.text" in capsys.readouterr().err
