# Brand

[`tokens.json`](tokens.json) is the only source for colours, typography, spacing and shape. Agents and the application read their values from here, so a brand change is a reviewed change to one file.

**These values are a placeholder.** Replace them with your own before the first click dummy.

## Put in your brand

1. Change the values under `color`. Keep the names `primary`, `grey` and `signal`, and the steps from light to dark. The status report uses `primary.300` for its motif.
2. Check under `semantic` which step is used for what.
3. Change `typography`, `spacingPx` and `shape`.
4. Run `python factory/scripts/contrast.py`. It calculates all pairs. If a colour fails, choose a darker step under `semantic`, not a lower minimum.
5. List pairs that look tempting but fail under `forbiddenTextPairs`. The script also tells you when such a pair does not fail any more.

## Rules

- Write semantic names such as `action.background`, not a colour value.
- Every semantic colour belongs to at least one pair with a minimum contrast: 4.5:1 for normal text and 3:1 for borders, focus rings and chart bars ([WCAG 2.2](https://www.w3.org/TR/WCAG22/), success criteria 1.4.3 and 1.4.11).
- Colour is never the only signal. Always add text or a symbol.
- The placeholder has no red. Show errors with text and a symbol.
- There is no logo in this repository. Use a neutral placeholder.

The placeholder shows a typical problem: white text on `primary.500` reaches less than 4.5:1, so `action.background` is one step darker. The gate `accessibility` blocks a brand that breaks a pair.
