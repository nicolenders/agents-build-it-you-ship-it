---
name: impact-check
description: Find out which other agents are affected by a change and propose them. Use it before you finish any work.
---

# Impact check

Answer one question: who else needs to know?

1. List the files you changed.
2. Look them up in `factory/impact-matrix.yml`, under `paths`.
3. Read `judgement` in the same file. Paths cannot show these changes: a new field, a new service, a changed criterion.
4. Think about what the matrix does not know. Who would be surprised by this change after the release?
5. For each affected agent, write down the reason and the urgency:
   - `now`: it has to act before the next step
   - `next`: it should act soon
   - `later`: it is enough before the release
6. If nobody is affected, explain why in `no_impact_reason`. "No impact" alone is not a reason.

Be specific. "The new field `comment` may contain names, so check who can read it" helps. "Please review" does not.

You propose. A person decides and starts the next agent.
