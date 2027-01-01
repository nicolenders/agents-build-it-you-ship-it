"""Calculate the WCAG 2.2 contrast of every colour pair in brand/tokens.json.

Usage: python factory/scripts/contrast.py [path/to/tokens.json]
Exit code 1 means that at least one pair breaks its rule.
"""

import json
import sys
from pathlib import Path

DEFAULT_TOKENS = Path(__file__).resolve().parents[2] / "brand" / "tokens.json"
TEXT_MINIMUM = 4.5  # WCAG 2.2, success criterion 1.4.3, normal text


def luminance(hex_color: str) -> float:
    """Relative luminance as defined in WCAG 2.2."""
    channels = [int(hex_color[i : i + 2], 16) / 255 for i in (1, 3, 5)]
    red, green, blue = (
        c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in channels
    )
    return 0.2126 * red + 0.7152 * green + 0.0722 * blue


def contrast(first: str, second: str) -> float:
    lighter, darker = sorted((luminance(first), luminance(second)), reverse=True)
    return (lighter + 0.05) / (darker + 0.05)


def resolve(tokens: dict, name: str) -> str:
    """Turn a semantic name or a palette name such as 'primary.600' into a hex value."""
    palette_name = tokens["semantic"].get(name, name)
    family, step = palette_name.split(".")
    return tokens["color"][family][step]


def check(tokens: dict) -> tuple[list[str], list[str]]:
    """Return one report line per pair, and the messages for broken rules."""
    report, problems = [], []
    for pair in tokens["pairs"]:
        names = f"{pair['foreground']} on {pair['background']}"
        ratio = contrast(
            resolve(tokens, pair["foreground"]), resolve(tokens, pair["background"])
        )
        report.append(f"{ratio:5.2f}:1  {names}")
        if ratio < pair["minimum"]:
            problems.append(
                f"{names} reaches {ratio:.2f}:1 but needs {pair['minimum']}:1. "
                "Choose a darker or lighter palette step in 'semantic'."
            )
    for pair in tokens["forbiddenTextPairs"]:
        names = f"{pair['foreground']} on {pair['background']}"
        ratio = contrast(
            resolve(tokens, pair["foreground"]), resolve(tokens, pair["background"])
        )
        report.append(f"{ratio:5.2f}:1  {names} (forbidden for normal text)")
        if ratio >= TEXT_MINIMUM:
            problems.append(
                f"{names} reaches {ratio:.2f}:1 and is no longer a failing pair. "
                "Remove it from 'forbiddenTextPairs'."
            )
    return report, problems


def main() -> int:
    path = Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT_TOKENS
    report, problems = check(json.loads(path.read_text(encoding="utf-8")))
    print("\n".join(report))
    for problem in problems:
        print(f"ERROR: {problem}", file=sys.stderr)
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
