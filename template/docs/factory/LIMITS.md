# What is not enforced

An honest list. These rules are requests, or only partly gates.

| Topic | Limit |
|---|---|
| Policies | Checks only block while the policies on `main` are active. An administrator of the project can change or delete them. |
| Second pair of eyes | The project is set up for one person, who has to approve every pull request. That covers what the agents write. For a pull request of this person, nobody else looks at it. Nothing enforces that the person reads the change before they approve. |
| Who the agent is | The gate compares the work record with the identity that opened the pull request. If the factory uses the shared sign-in, all agents look the same, and the gate can only tell agents from people. |
| Tools of an agent | Agents have only the tools of the factory. But `run_command` opens a shell in the sandbox, and a command could ask the sandbox for the identity of the agent. With it, it could do what the rights in Azure DevOps allow: push branches and open pull requests. It cannot approve, merge or bypass a policy. |
| The "Never" list | This part of an agent file is text. Only the rules that also appear in [GATES.md](GATES.md) are enforced. |
| Handovers | The line manager starts only the next station, and only after the merge. If a person opens the chat of another agent directly, this order does not apply. |
| `agent: human` | With the shared sign-in, the gate still sees that an agent opened the pull request and rejects this name. Without the variable `FACTORY_IDENTITIES`, the pipeline stops. |
| Pipeline files | The scripts and the policy of the gates come from `main`, but the pipeline file comes from the pull request itself. A pull request that changes `pipelines/` can therefore switch a gate off and still look green. The host lets only the `devops-engineer` push such a change. Read every change under `pipelines/` before you approve. |
| Steps without a product | A check skips a step when the file it needs does not exist. If somebody deletes or renames `src/Dockerfile`, `src/web/package.json` or the solution in `src/api/`, the check stays green and tests less. Look at deleted files in a pull request. |
| Backup and rollback | Until `infra/tests/product.sh` is filled in, no value is saved and read like a user does. The log says "NOT TESTED". |
| Traceability | The gate sees that a test names a criterion. It cannot see whether the test proves it. |
| Browsers | The user tests run in Chromium only. Nobody has tested Firefox, Safari or a screen reader. |
| Same mistake twice | An agent that writes code and test can misunderstand both in the same way. The user test is written earlier and approved by a person, which reduces the risk. |
| Impact check | The gate sees that there is an answer, not whether it is right. The matrix adds the usual candidates. |
| Mockups | Only PNG files are checked for colour, not their SVG or HTML source. |
| Accessibility | Automated checks find only a part of all problems. They do not prove conformity with WCAG 2.2. |
| Status report | The numbers come from a script. The traffic light is a judgement, and no check proves it. The numbers are also only as good as the files in `project/`. |
| Requirements from a work item | `ticket_check.py` is no gate. A person has to run it. |
| Work limit | The line manager starts nothing new while three agents have open work. More than 400 changed lines cause a warning, not a block. |
