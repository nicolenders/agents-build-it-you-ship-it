# What is not enforced

An honest list. These rules are requests, or only partly gates.

| Topic | Limit |
|---|---|
| Ruleset | Checks only block after a person has activated the ruleset. An admin can also change or delete it. |
| Who the agent is | An agent names itself in the work record. It could claim to be somebody else. The damage is limited, because each name opens only its own folders: a developer agent that claims to be the requirements engineer can change a user test, but not code in the same pull request. A reviewer has to notice the wrong name. |
| `agent: human` | An agent that claims to be a person escapes the ownership gate. All other gates still apply. |
| `ci.yml` | This workflow comes from the pull request itself, so a pull request can change it. A change under `.github/` needs a code owner. |
| Names of checks | A new workflow in a pull request could report a check with the name of a gate. This also needs a code owner's approval, so look closely at every change under `.github/`. |
| Traceability | The gate sees that a test names a criterion. It cannot see whether the test proves it. |
| Same mistake twice | An agent that writes code and test can misunderstand both in the same way. The user test is written earlier and approved by a person, which reduces the risk. |
| Impact check | The gate sees that there is an answer, not whether it is right. The matrix adds the usual candidates. |
| Mockups | Only PNG files are checked for colour, not their SVG or HTML source. |
| Accessibility | Automated checks find only a part of all problems. They do not prove conformity with WCAG 2.2. |
| Local agents | An agent in an editor works with the rights of the signed-in person. The limits of the Copilot cloud agent do not apply there. Only the ruleset protects `main`. |
| Tools | An agent with write access to another system, such as a ticket system, can change it without a pull request. |
| Work limit | More than three open agent pull requests or more than 400 changed lines cause a warning, not a block. |
