---
origin: setup-example
---

# Accessibility review of REQ-007

Done during the setup with Claude Code. It is an example of the format, not a run of `accessibility-specialist`, and not a statement of conformity with WCAG 2.2. Automated checks find only a part of all problems.

## Findings

| ID | Severity | Location | Evidence | Recommendation | Who |
|---|---|---|---|---|---|
| A11Y-001 | serious | Click dummy, save button | White on `#9B6FDF` reaches 3.66:1 and needs 4.5:1 (WCAG 1.4.3). Intentional for the demo, see [`known-findings.yml`](../../../../factory/known-findings.yml). The product uses `action.background` and passes. | Keep it in the click dummy only. | `click-dummy-designer` |
| A11Y-002 | moderate | Chart in the product | The chart shrinks as a whole. With twelve months on a phone that is 320 pixels wide, its text is about 4 pixels high. The table below has the same values in normal size. | Show fewer months on narrow screens. | `frontend-developer` |

## Automated checks

axe-core with the rules for WCAG 2.0, 2.1 and 2.2, level A and AA, on seven states of the product in both languages: no finding. The same run finds A11Y-001 in the click dummy. The tests are in [`accessibility.spec.ts`](../../../../src/e2e/checks/accessibility.spec.ts) and run in every pull request.

## Also tested by script

- The whole form works with the keyboard, including the question before replacing.
- After an error, the focus is on the wrong field, and the message is connected to it.
- The question gets the focus when it appears. After the answer, the focus is back in the form.
- No sideways scrolling at 320 pixels (WCAG 1.4.10).

## Not checked

Nobody has done these checks by hand yet:

- [ ] Screen reader (NVDA, VoiceOver)
- [ ] Firefox and Safari
- [ ] High contrast mode of Windows
- [ ] Text at 200 %
