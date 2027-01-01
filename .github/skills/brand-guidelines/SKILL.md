---
name: brand-guidelines
description: Colours, typography, spacing and shape of the brand. Use it whenever you create or review something that people see.
---

# Brand guidelines

`brand/tokens.json` is the only source of values. `brand/README.md` explains the rules. Read both before you start.

- Use semantic names such as `action.background`. In HTML and CSS, turn them into custom properties such as `--action-background`, and copy the value from the file.
- Use only pairs that are listed under `pairs`. Never put text on a pair from `forbiddenTextPairs`.
- Take the typeface, the corners and the motif from the file, too. No logo, use a neutral placeholder.
- Colour is never the only signal. Add text or a symbol.
- If a value is missing, do not invent one. Propose it in your work record, because people change the brand.
- Mockups are the exception: they use black, white and grey only.

Check contrast with `python factory/scripts/contrast.py`.
