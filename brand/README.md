# Demo brand

[`tokens.json`](tokens.json) is the only source for colours, typography, spacing and shape. Agents and the application read their values from here, so a brand change is a reviewed change to one file.

## Rules

- Typeface Arial, square corners everywhere, no rounded boxes.
- Offset squares are the recurring motif.
- Signal colours (yellow, green, blue) are used sparingly. Colour is never the only signal: always add text or a symbol.
- The palette has no red. Show errors with text and a symbol.
- There is no logo in this repository. Use a neutral placeholder.

## Use semantic names, not palette values

Write `action.background`, not `#7C59B2`. Every semantic colour belongs to at least one pair with a minimum contrast: 4.5:1 for normal text and 3:1 for borders, focus rings and chart bars ([WCAG 2.2](https://www.w3.org/TR/WCAG22/), success criteria 1.4.3 and 1.4.11).

| Combination | Contrast | Normal text |
|---|---|---|
| White on `#9B6FDF` (primary violet) | 3.66:1 | fails |
| White on `#00D17C` (green) | 2.02:1 | fails |
| White on `#7C59B2` (`action.background`) | 5.35:1 | passes |
| White on `#5D4386` (`action.backgroundHover`) | 8.04:1 | passes |

The primary violet of this brand is not accessible behind white text. That is why the action colour is one step darker.

Check all pairs with `python factory/scripts/contrast.py`.
