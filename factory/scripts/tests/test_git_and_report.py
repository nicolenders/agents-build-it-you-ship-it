import subprocess

import gates
import pr_report
from test_gates import BASE, TOKENS, context, record
from trees import GitTree, changes


def commit(path, files, message):
    for name, text in files.items():
        (path / name).parent.mkdir(parents=True, exist_ok=True)
        (path / name).write_text(text, encoding="utf-8")
    run = lambda *args: subprocess.run(["git", *args], cwd=path, check=True, capture_output=True, text=True)
    run("add", "-A")
    run("-c", "user.name=t", "-c", "user.email=t@example.invalid", "-c", "commit.gpgsign=false", "commit", "-m", message)
    return run("rev-parse", "HEAD").stdout.strip()


def test_git_tree_and_command(tmp_path, monkeypatch, capsys):
    subprocess.run(["git", "init", "-q", tmp_path], check=True)
    base = commit(tmp_path, BASE, "base")
    (tmp_path / "brand/tokens.json").rename(tmp_path / "moved.json")
    head = commit(tmp_path, {"src/ä.cs": "x"}, "head")
    diff = changes(GitTree(base, tmp_path), GitTree(head, tmp_path))
    assert diff == {"brand/tokens.json": "D", "moved.json": "A", "src/ä.cs": "A"}

    monkeypatch.chdir(tmp_path)
    assert gates.main(["ownership", "--base", base, "--head", head]) == 1
    assert "BLOCKED ownership" in capsys.readouterr().out
    assert gates.main(["languages", "--base", base, "--head", head]) == 0


def test_report_names_proposals_that_the_record_forgot():
    rec = record(impact=[{"agent": "frontend-developer", "reason": "New colour", "urgency": "now"}], no_impact_reason=...)
    text = pr_report.render(context(files={"brand/tokens.json": TOKENS + " "}, rec=rec), 10, 1)
    assert "- **frontend-developer** (before the next step): New colour" in text
    assert "- **accessibility-specialist**: Brand token" in text
    assert "Work limit" not in text


def test_report_shows_untrusted_text_as_plain_text():
    rec = record(no_impact_reason="@nicolenders <img src=x> [click](https://example.invalid)")
    text = pr_report.render(context(rec=rec), 0, None)
    assert "@nicolenders" not in text and "<img" not in text and "](" not in text


def test_work_limit_warns():
    text = pr_report.render(context(), 401, 4)
    assert "401 changed lines" in text and "4 agent pull requests" in text


def test_generated_files_do_not_count():
    assert pr_report.changed_lines(b"10\t5\ta.py\x00900\t0\tfactory/requirements.txt\x00-\t-\ta.png\x00") == 15
