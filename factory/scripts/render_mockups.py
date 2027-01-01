"""Render the SVG source of every mockup to a PNG with the same name.

Usage: python factory/scripts/render_mockups.py [REQ-007]
"""

import sys
from pathlib import Path

import resvg_py

from trees import git

SCALE = 2  # Sharp enough for a projector


def render(source: Path) -> Path:
    target = source.with_suffix(".png")
    target.write_bytes(
        resvg_py.svg_to_bytes(
            svg_path=str(source), zoom=SCALE, background="#FFFFFF", sans_serif_family="Liberation Sans"
        )
    )
    return target


def main(root: Path, requirement: str = "REQ-") -> int:
    sources = sorted(root.glob(f"spec/requirements/{requirement}*/mockups/*.svg"))
    for source in sources:
        print(f"Wrote {render(source).relative_to(root)}")
    if not sources:
        print(f"No SVG files found for {requirement}.", file=sys.stderr)
    return 0 if sources else 1


if __name__ == "__main__":
    sys.exit(main(Path(git("rev-parse", "--show-toplevel").decode().strip()), *sys.argv[1:2]))
