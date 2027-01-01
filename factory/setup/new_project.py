"""Turn the template into your project. Run it once, in your copy of the template.

Usage: python factory/setup/new_project.py --name "My Product" --repo OWNER/REPO [--owner LOGIN]

It changes files only, never Git or GitHub, and removes itself at the end.
"""

import argparse
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
README = "factory/setup/project-readme.md"
ONLY_FOR_THE_START = [README, "factory/setup/new_project.py", "factory/scripts/tests/test_new_project.py"]


def short_name(name: str) -> str:
    """Part of the Azure resource names, so 2 to 20 lowercase letters, numbers and single hyphens."""
    plain = name.lower().translate(str.maketrans({"ä": "ae", "ö": "oe", "ü": "ue", "ß": "ss"}))
    return re.sub(r"[^a-z0-9]+", "-", plain).lstrip("-0123456789")[:20].strip("-")


def replace(root: Path, path: str, old: str, new: str) -> tuple[Path, str]:
    text = (root / path).read_text(encoding="utf-8")
    if old not in text:
        raise ValueError(f"{path} does not contain '{old}'. Is this a fresh copy of the template?")
    return root / path, text.replace(old, new)


def start(root: Path, name: str, repo: str, owner: str) -> str:
    """Returns the short name. Checks everything first, so that an error changes nothing."""
    if not (root / README).is_file():
        raise ValueError("This project has already been started.")
    name = " ".join(name.split())
    short = short_name(name)
    if len(short) < 2:
        raise ValueError("The name needs at least two letters from a to z.")
    if not re.fullmatch(r"[\w-]+/[\w.-]+", repo, re.ASCII):
        raise ValueError("Write the repository as OWNER/REPO.")
    if not re.fullmatch(r"[\w-]+(/[\w-]+)?", owner, re.ASCII):
        raise ValueError("The owner has to be a GitHub login or ORGANISATION/TEAM, without @.")

    readme = (root / README).read_text(encoding="utf-8")
    for key, value in {"name": name, "repo": repo, "folder": repo.split("/")[1]}.items():
        readme = readme.replace("{{" + key + "}}", value)
    parameters, text = replace(root, "infra/main.bicepparam", "applicationName = 'product'", f"applicationName = '{short}'")
    image = "ghcr.io/owner/name@"
    if image not in text:
        raise ValueError(f"infra/main.bicepparam does not contain '{image}'.")
    changed = [
        (root / "README.md", readme),
        replace(root, ".github/CODEOWNERS", "@OWNER", f"@{owner}"),
        replace(root, "compose.yaml", "\nname: product\n", f"\nname: {short}\n"),
        (parameters, text.replace(image, f"ghcr.io/{repo.lower()}@")),
    ]

    (root / "LICENSE").rename(root / "factory/LICENSE")
    for path, content in changed:
        path.write_text(content, encoding="utf-8", newline="\n")
    for path in ONLY_FOR_THE_START:
        (root / path).unlink()
    return short


def main(arguments: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Turn the template into your project.")
    parser.add_argument("--name", required=True, help="name of the product, as people should read it")
    parser.add_argument("--repo", required=True, help="your repository on GitHub, as OWNER/REPO")
    parser.add_argument("--owner", help="login of the code owner, default: the owner of the repository")
    args = parser.parse_args(arguments)
    try:
        short = start(ROOT, args.name, args.repo, args.owner or args.repo.split("/")[0])
    except (ValueError, OSError) as error:
        print(error, file=sys.stderr)
        return 1
    print(f"The project '{args.name}' is ready. Its short name is '{short}'.")
    print("Next: commit and push, see docs/factory/START.md.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
