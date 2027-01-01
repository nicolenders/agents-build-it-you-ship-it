"""Check the release notes before a version is published.

Usage: python factory/scripts/release.py [version]

Without a version, all versions in docs/releases are checked.
"""

import re
import sys
from pathlib import Path

from spec_model import load_requirements
from status import published_tags, state
from trees import DiskTree, Tree

LANGUAGES = ["en", "de"]
VERSION = re.compile(r"(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)")
ENTRY_END = re.compile(r"\((REQ-\d{3})\)$")
# The page "What's new" shows exactly these kinds of lines.
ALLOWED_LINE = re.compile(r"(# |## |- )?[^\s#>|`*\-].*")


def versions(tree: Tree) -> list[str]:
    return sorted({re.sub(r"\.[a-z]+\.md$", "", path.rsplit("/", 1)[1]) for path in tree.find("docs/releases/*.*.md")})


def shape(text: str) -> list[str]:
    """What has to be equal in both languages: kinds of lines and requirements."""
    found = []
    for line in filter(None, text.splitlines()):
        requirement = ENTRY_END.search(line)
        kind = line.split(" ", 1)[0] if line.startswith(("#", "-")) else "text"
        found.append(f"{kind} {requirement[1] if requirement else ''}".strip())
    return found


def problems(tree: Tree, version: str) -> list[str]:
    if not VERSION.fullmatch(version):
        return [f"'{version}' is not a version such as 1.2.0. Leave out the v."]
    paths = [f"docs/releases/{version}.{language}.md" for language in LANGUAGES]
    missing = [path for path in paths if path not in tree.entries]
    if missing:
        return [f"{path} is missing. Write the notes in both languages." for path in missing]

    found = []
    texts = [tree.text(path) for path in paths]
    for path, text in zip(paths, texts, strict=True):
        if not text.startswith(f"# Version {version}\n"):
            found.append(f"{path} has to start with '# Version {version}'.")
        found += [
            f"{path}:{number} uses Markdown that the application does not show: {line[:60]}"
            for number, line in enumerate(text.splitlines(), 1)
            if line and not ALLOWED_LINE.fullmatch(line)
        ]
    if shape(texts[0]) != shape(texts[1]):
        found.append("The two languages differ in their headings, entries or requirements. Write the same entries in the same order.")

    built = {item.id for item in load_requirements(tree) if state(tree, item, []) == "built"}
    named = {entry.split()[-1] for entry in shape(texts[0]) if "REQ-" in entry}
    found += [f"{requirement} is in the release notes, but it is not built." for requirement in sorted(named - built)]
    if f"\n## {version}\n" not in tree.text("CHANGELOG.md"):
        found.append(f"CHANGELOG.md has no section '## {version}'.")
    return found


def main(arguments: list[str]) -> int:
    root = Path(__file__).resolve().parents[2]
    tree = DiskTree(root)
    wanted = arguments or versions(tree)
    found = [problem for version in wanted for problem in problems(tree, version)]
    if arguments and f"v{arguments[0]}" in published_tags(root):
        found.append(f"v{arguments[0]} is already published. Choose the next version.")
    for problem in found:
        print(f"PROBLEM {problem}")
    if not found:
        print(f"OK {', '.join(wanted) or 'no release notes yet'}")
    return 1 if found else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
