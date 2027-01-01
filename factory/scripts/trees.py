"""Read repository content from Git objects, from disk or from memory.

The gates never check out or run the content of a pull request. They read it as data.
"""

import subprocess
from pathlib import Path, PurePosixPath

MAX_FILE_BYTES = 10_000_000


def git(*args: str, cwd: Path | None = None) -> bytes:
    return subprocess.run(["git", *args], cwd=cwd, check=True, capture_output=True).stdout


def matches(path: str, patterns: list[str]) -> bool:
    """Glob match where ** crosses folders and * does not."""
    return any(PurePosixPath(path).full_match(pattern) for pattern in patterns)


class Tree:
    """A set of files. entries maps each path to a value that changes with the content."""

    entries: dict[str, str]

    def read(self, path: str) -> bytes:
        raise NotImplementedError

    def text(self, path: str) -> str:
        return self.read(path).decode("utf-8")

    def find(self, *patterns: str) -> list[str]:
        return sorted(path for path in self.entries if matches(path, list(patterns)))


class GitTree(Tree):
    """The files of one commit, read without a checkout."""

    def __init__(self, revision: str, cwd: Path | None = None):
        self.cwd = cwd
        self.entries = {}
        for line in git("ls-tree", "-r", "-z", "--end-of-options", revision, cwd=cwd).split(b"\0"):
            if line:
                meta, path = line.split(b"\t", 1)
                mode, kind, sha = meta.decode().split()
                self.entries[path.decode("utf-8", "replace")] = f"{mode} {kind} {sha}"

    def read(self, path: str) -> bytes:
        _, kind, sha = self.entries[path].split()
        if kind != "blob":
            raise ValueError(f"{path} is a {kind}, not a file")
        if int(git("cat-file", "-s", sha, cwd=self.cwd)) > MAX_FILE_BYTES:
            raise ValueError(f"{path} is larger than {MAX_FILE_BYTES} bytes")
        return git("cat-file", "blob", sha, cwd=self.cwd)


class DiskTree(Tree):
    """The working directory, without files that Git ignores."""

    def __init__(self, root: Path):
        self.root = root
        listed = git("ls-files", "-z", "--cached", "--others", "--exclude-standard", cwd=root)
        names = [name.decode() for name in listed.split(b"\0") if name]
        self.entries = {name: name for name in names if (root / name).is_file()}

    def read(self, path: str) -> bytes:
        return (self.root / path).read_bytes()


class MemoryTree(Tree):
    """Used by the tests."""

    def __init__(self, files: dict[str, str | bytes]):
        self.files = {p: c.encode() if isinstance(c, str) else c for p, c in files.items()}
        self.entries = {path: content.hex() for path, content in self.files.items()}

    def read(self, path: str) -> bytes:
        return self.files[path]


def changes(base: Tree, head: Tree) -> dict[str, str]:
    """Map every changed path to A (added), M (modified) or D (deleted).

    A rename is a deletion and an addition, so nobody can move a file past a gate.
    """
    result = {}
    for path in sorted(base.entries.keys() | head.entries.keys()):
        if path not in base.entries:
            result[path] = "A"
        elif path not in head.entries:
            result[path] = "D"
        elif base.entries[path] != head.entries[path]:
            result[path] = "M"
    return result
