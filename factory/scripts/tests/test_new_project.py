"""Starting a project, in a copy of the files that the script changes."""

import importlib.util
import shutil

import pytest

from spec_model import FACTORY

ROOT = FACTORY.parent
SPEC = importlib.util.spec_from_file_location("new_project", FACTORY / "setup/new_project.py")
new_project = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(new_project)
FILES = ["README.md", "LICENSE", ".github/CODEOWNERS", "compose.yaml", "infra/main.bicepparam", *new_project.ONLY_FOR_THE_START]


@pytest.fixture
def copy(tmp_path):
    for path in FILES:
        (tmp_path / path).parent.mkdir(parents=True, exist_ok=True)
        shutil.copy(ROOT / path, tmp_path / path)
    return tmp_path


def content(root):
    return {p.relative_to(root).as_posix(): p.read_text(encoding="utf-8") for p in root.rglob("*") if p.is_file()}


def test_the_names_are_everywhere(copy):
    assert new_project.start(copy, "Größen Planer", "My-Org/Planner", "nora") == "groessen-planer"
    files = content(copy)
    assert files["README.md"].startswith("# Größen Planer\n") and "{{" not in files["README.md"]
    assert "@nora" in files[".github/CODEOWNERS"] and "@OWNER" not in files[".github/CODEOWNERS"]
    assert "\nname: groessen-planer\n" in files["compose.yaml"]
    assert "applicationName = 'groessen-planer'" in files["infra/main.bicepparam"]
    assert "ghcr.io/my-org/planner@sha256" in files["infra/main.bicepparam"]
    assert "factory/LICENSE" in files and "LICENSE" not in files
    assert not set(new_project.ONLY_FOR_THE_START) & set(files)
    with pytest.raises(ValueError, match="already been started"):
        new_project.start(copy, "Again", "a/b", "a")


@pytest.mark.parametrize("name, repo, owner, message", [
    ("123", "a/b", "a", "at least two letters"),
    ("Planner", "https://github.com/a/b", "a", "OWNER/REPO"),
    ("Planner", "a/b", "@a", "without @"),
])
def test_a_wrong_input_changes_nothing(copy, name, repo, owner, message):
    before = content(copy)
    with pytest.raises(ValueError, match=message):
        new_project.start(copy, name, repo, owner)
    assert content(copy) == before


@pytest.mark.parametrize("name, short", [
    ("A very long name of a product", "a-very-long-name-of"),
    ("2nd Try!", "nd-try"),
])
def test_short_names_fit_azure(name, short):
    assert new_project.short_name(name) == short
