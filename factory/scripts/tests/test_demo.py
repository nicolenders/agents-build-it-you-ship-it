"""The prepared steps of the demo, run from start to end in a temporary folder."""

import subprocess

import pytest

import demo
from spec_model import FACTORY

ROOT = FACTORY.parent


def main_of(folder):
    return subprocess.run(["git", "rev-parse", "main", "origin/main"], cwd=folder, capture_output=True, text=True).stdout.split()


@pytest.fixture(scope="module")
def folder(tmp_path_factory):
    target = tmp_path_factory.mktemp("demo") / "copy"
    demo.reset(ROOT, target, "HEAD")
    return target


def test_the_whole_demo(folder, capfd):
    start = main_of(folder)
    assert demo.git(folder, "remote", "get-url", "--push", "origin").startswith(str(folder.resolve()))

    with pytest.raises(demo.DemoError, match="Approve it first"):
        demo.fallback_click_dummy(folder)
    demo.fallback_requirement(folder)
    assert demo.approve(folder, lambda _: "no") == 1
    assert main_of(folder) == start
    assert demo.approve(folder, lambda _: "yes") == 0
    assert "| REQ-013 | Export the results of a year | approved |" in (folder / "spec/STATUS.md").read_text(encoding="utf-8")

    demo.fallback_click_dummy(folder)
    assert demo.approve(folder, lambda _: "yes") == 0
    approved = main_of(folder)
    assert approved[0] == approved[1] != start[0]

    capfd.readouterr()
    assert demo.break_test(folder) == 1
    assert "BLOCKED protected-tests" in (output := capfd.readouterr().out)
    assert output.count("BLOCKED") == 1
    assert demo.impact(folder) == 0
    assert "**requirements-engineer** (next)" in capfd.readouterr().out
    assert demo.approve(folder, lambda _: pytest.fail("a blocked change must not be offered")) == 1
    assert main_of(folder) == approved

    demo.reset(ROOT, folder, "HEAD")
    assert main_of(folder) == start


def test_reset_keeps_foreign_folders(tmp_path):
    (tmp_path / "work.txt").write_text("important")
    with pytest.raises(demo.DemoError, match="not created by this script"):
        demo.reset(ROOT, tmp_path, "HEAD")
    assert (tmp_path / "work.txt").exists()


def test_steps_refuse_to_run_outside_of_the_demo(monkeypatch):
    monkeypatch.chdir(ROOT)
    with pytest.raises(demo.DemoError, match="not the demo folder"):
        demo.demo_folder()
