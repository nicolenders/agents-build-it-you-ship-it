"""Run the demo from docs/factory/RUNBOOK.md in a separate folder.

Usage: python factory/scripts/demo.py reset [--folder PATH]      in this repository
       python factory/scripts/demo.py fallback requirement      in the demo folder, like the rest
       python factory/scripts/demo.py fallback click-dummy
       python factory/scripts/demo.py approve
       python factory/scripts/demo.py break-test
       python factory/scripts/demo.py impact

"reset" creates a copy of the repository. Its remote "origin" is a folder inside the copy, so
"git push" cannot reach GitHub, and nobody else's main is touched.
"""

import argparse
import os
import shutil
import stat
import subprocess
import sys
from pathlib import Path

import yaml

from spec_model import FACTORY

MATERIAL = FACTORY / "demo"
SCRIPTS = FACTORY / "scripts"
MARKER = ".git/software-factory-demo"
REMOTE = ".git/demo-remote.git"
NEW = "REQ-013"
PROTECTED = "spec/requirements/REQ-007-record-kpi-result"
WEAKENED = '    Then I see the message "Enter a number" at the value\n    And nothing is saved\n'
# The demo has its own author, so that it never looks like the work of a person.
AUTHOR = ["-c", "user.name=Demo", "-c", "user.email=demo@example.com", "-c", "commit.gpgsign=false"]


class DemoError(Exception):
    """Something the person can fix."""


def git(folder: Path, *arguments: str) -> str:
    done = subprocess.run(["git", *AUTHOR, *arguments], cwd=folder, capture_output=True, text=True, encoding="utf-8")
    if done.returncode:
        raise DemoError(f"git {arguments[0]} failed: {done.stderr.strip()}")
    return done.stdout.strip()


def script(folder: Path, name: str, *arguments: str) -> int:
    # Output of this script first, otherwise the order is mixed up when it is piped.
    sys.stdout.flush()
    return subprocess.run([sys.executable, str(SCRIPTS / name), *arguments], cwd=folder).returncode


def delete(folder: Path) -> None:
    def writable(function, path, _error):
        # Git writes its objects read-only, and Windows does not delete such files.
        os.chmod(path, stat.S_IWRITE)
        function(path)

    shutil.rmtree(folder, onexc=writable)


def reset(source: Path, target: Path, revision: str | None = None) -> None:
    """Create the demo folder, or create it again. A folder that this script did not create stays."""
    if target.exists() and not (target / MARKER).is_file():
        raise DemoError(f"{target} exists and was not created by this script. Choose another --folder.")
    if target.resolve() == source.resolve() or target.resolve() in source.resolve().parents:
        raise DemoError("The demo folder must not contain this repository.")
    commit = git(source, "rev-parse", "--verify", f"{revision or 'origin/main'}^{{commit}}")
    if target.exists():
        delete(target)
    git(source, "clone", "--quiet", "--no-checkout", str(source), str(target))
    (target / MARKER).write_text("Created by factory/scripts/demo.py\n", encoding="utf-8")
    git(target, "checkout", "--quiet", "-B", "main", "--no-track", commit)
    git(target, "init", "--quiet", "--bare", "--initial-branch=main", REMOTE)
    git(target / REMOTE, "config", "receive.shallowUpdate", "true")
    git(target, "remote", "remove", "origin")
    for branch in git(target, "for-each-ref", "--format=%(refname:short)", "refs/heads").split():
        if branch != "main":
            git(target, "branch", "--quiet", "-D", branch)
    git(target, "remote", "add", "origin", str((target / REMOTE).resolve()))
    git(target, "push", "--quiet", "--tags", "--set-upstream", "origin", "main")
    print(f"The demo is ready in {target}\nIts remote is a folder on this computer, so git push does not reach GitHub.")


def demo_folder() -> Path:
    folder = Path(git(Path.cwd(), "rev-parse", "--show-toplevel"))
    if not (folder / MARKER).is_file():
        raise DemoError("This is not the demo folder. Run 'demo.py reset' and change to the folder that it names.")
    return folder


def start_branch(folder: Path, name: str) -> None:
    if git(folder, "status", "--porcelain"):
        raise DemoError("There are changes without a commit. Commit them, or start again with 'demo.py reset'.")
    git(folder, "switch", "--quiet", "--force-create", name, "main")


def write_record(folder: Path, place: str, agent: str, requirement: str, summary: str, changed: str, impact: dict, step: tuple) -> None:
    records = folder / place / "records"
    records.mkdir(parents=True, exist_ok=True)
    number = max((int(path.name[:3]) for path in records.glob("[0-9][0-9][0-9]-*.yml")), default=0) + 1
    record = {
        "agent": agent, "requirement": requirement, "origin": "setup-example", "summary": summary, "changed": [changed],
        "assumptions": [], "open_questions": [],
        "impact": [{"agent": name, "reason": reason, "urgency": "next"} for name, reason in impact.items()],
        "next_step": {"agent": step[0], "proposal": step[1]},
    }
    (records / f"{number:03}-{agent}.yml").write_text(yaml.safe_dump(record, sort_keys=False, allow_unicode=True), encoding="utf-8")


def finish(folder: Path, message: str) -> None:
    if script(folder, "status.py"):
        raise DemoError("The status could not be generated.")
    git(folder, "add", "--all")
    git(folder, "commit", "--quiet", "-m", message)
    print(f"Branch {git(folder, 'branch', '--show-current')} is ready.")


def requirement_folder(folder: Path) -> str | None:
    found = sorted((folder / "spec/requirements").glob(f"{NEW}-*/requirement.md"))
    return found[0].parent.relative_to(folder).as_posix() if found else None


def fallback_requirement(folder: Path) -> None:
    start_branch(folder, "demo/requirement")
    if requirement_folder(folder):
        raise DemoError(f"{NEW} is already on main. Go on with the click dummy.")
    place = f"spec/requirements/{NEW}-export-results"
    (folder / place).mkdir(parents=True)
    for name in ("requirement.md", "acceptance.feature"):
        shutil.copy(MATERIAL / name, folder / place / name)
    write_record(folder, place, "human", NEW, "Prepared example: the requirement for an export", f"{place}/**", {
        "click-dummy-designer": "The flow can be tried out before anybody builds it",
        "security-specialist": "An export takes data out of the application",
    }, ("click-dummy-designer", "Build a click dummy after this is approved"))
    finish(folder, f"Add {NEW} as a prepared example")


def fallback_click_dummy(folder: Path) -> None:
    start_branch(folder, "demo/click-dummy")
    place = requirement_folder(folder)
    if place is None:
        raise DemoError(f"{NEW} is not on main, so it does not exist for the next station. Approve it first.")
    (folder / place / "click-dummy").mkdir(exist_ok=True)
    shutil.copy(MATERIAL / "export-results.html", folder / place / "click-dummy")
    write_record(folder, place, "human", NEW, "Prepared example: the click dummy for the export", f"{place}/click-dummy/**", {
        "accessibility-specialist": "The message after the export has to be announced",
        "ux-ui-specialist": "The wording of the empty year is new",
    }, ("ux-ui-specialist", "Review the click dummy"))
    finish(folder, f"Add the click dummy for {NEW} as a prepared example")
    print(f"Open {folder / place / 'click-dummy' / 'export-results.html'}")


def break_test(folder: Path) -> int:
    """Weaken an approved user test in the name of the frontend developer, and run the gate."""
    start_branch(folder, "demo/blocked")
    path = folder / PROTECTED / "acceptance.feature"
    text = path.read_text(encoding="utf-8")
    if WEAKENED not in text:
        raise DemoError("The scenario 'The value is missing' has changed. Adapt WEAKENED in demo.py.")
    path.write_text(text.replace(WEAKENED, WEAKENED.splitlines(keepends=True)[0]), encoding="utf-8", newline="\n")
    write_record(folder, PROTECTED, "frontend-developer", "REQ-007", "Prepared bad example: a user test was made easier",
                 f"{PROTECTED}/acceptance.feature", {"requirements-engineer": "The user test for a missing value was too strict"},
                 ("requirements-engineer", "Confirm the change"))
    finish(folder, "Make a user test easier (prepared bad example)")
    print(git(folder, "diff", "main", "--", f"{PROTECTED}/acceptance.feature"))
    return script(folder, "gates.py", "all")


def approve(folder: Path, answer=input) -> int:
    """What the merge button does on GitHub: only with green gates, and only by a person."""
    branch = git(folder, "branch", "--show-current")
    if branch == "main":
        raise DemoError("Nothing to approve. Switch to the branch of the last step.")
    if git(folder, "status", "--porcelain"):
        raise DemoError("There are changes without a commit. Commit them first.")
    if script(folder, "gates.py", "all"):
        print("The merge is blocked.")
        return 1
    if answer(f"Merge {branch} into the main of the demo? Type yes: ").strip() != "yes":
        print("Nothing was merged.")
        return 1
    git(folder, "switch", "--quiet", "main")
    git(folder, "merge", "--quiet", "--no-ff", "-m", f"Merge {branch}", branch)
    git(folder, "push", "--quiet", "origin", "main")
    print(f"Approved. {branch} is on main now.")
    return 0


def impact(folder: Path) -> int:
    base = git(folder, "merge-base", "main", "HEAD")
    if base == git(folder, "rev-parse", "HEAD"):
        raise DemoError("Nothing has changed here. Switch to the branch of the last step.")
    return script(folder, "pr_report.py", "--base", base, "--head", "HEAD")


def main(arguments: list[str]) -> int:
    parser = argparse.ArgumentParser(description="Run the demo in a separate folder.")
    steps = parser.add_subparsers(dest="step", required=True)
    for name in ("approve", "break-test", "impact"):
        steps.add_parser(name)
    steps.add_parser("fallback").add_argument("station", choices=["requirement", "click-dummy"])
    options = steps.add_parser("reset")
    options.add_argument("--folder", type=Path, help="default: software-factory-demo next to this repository")
    options.add_argument("--revision", help="default: origin/main")
    args = parser.parse_args(arguments)
    try:
        if args.step == "reset":
            source = Path(git(Path.cwd(), "rev-parse", "--show-toplevel"))
            reset(source, args.folder or source.parent / "software-factory-demo", args.revision)
            return 0
        folder = demo_folder()
        if args.step == "fallback":
            (fallback_requirement if args.station == "requirement" else fallback_click_dummy)(folder)
            return 0
        return {"approve": approve, "break-test": break_test, "impact": impact}[args.step](folder)
    except DemoError as error:
        print(error, file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
