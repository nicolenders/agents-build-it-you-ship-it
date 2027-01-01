---
origin: setup-example
---

# Security review of REQ-007

Done during the setup with Claude Code, by reading the code and by calling the API. It is an example of the format, not a run of `security-specialist`, and it does not replace a penetration test.

**Worth protecting:** the values that management sees, and the names of the people who recorded them. **Who could misuse it:** a signed-in person without the role lead, or a foreign web page that a lead has open at the same time.

## Findings

| ID | Severity | Location | Evidence | Recommendation | Who |
|---|---|---|---|---|---|
| SEC-001 | moderate | `src/api/Tracker.Api/Access/AccessRules.cs` | The role is stored in the cookie for up to eight hours. A lead who becomes a viewer can still record values until the cookie ends. | Read the role on each request, or shorten the time. Decide this together with the sign-in for production (ADR-003). | `software-architect` |
| SEC-002 | moderate | `src/api/Tracker.Api/Program.cs` | The keys that protect the cookie live only in the container. A restart ends all sessions, and two copies of the container could not read each other's cookies. | Store the keys outside of the container before production. | `devops-engineer` |
| SEC-003 | minor | `KeyFigureEndpoints.cs`, `RecordAsync` | A replaced value is gone, and nobody sees who replaced it. This is out of scope of the requirement. | Decide whether management figures need a history. | `requirements-engineer` |
| SEC-004 | minor | `requirement.md` | How long a name may be kept is an open question. | The person responsible for data protection has to answer it. | a person |

**Later:** SEC-002 is fixed. The keys are in the database now, and a test named SEC-002 proves that a sign-in survives a restart. The keys are stored without extra encryption, so whoever can read the database can also create a sign-in.

## Checked without a finding

- Viewers and contributors get status 403 from the API. Tests prove it for every address that changes data.
- Values outside the range, texts, and months in the future are rejected by the API, not only by the form.
- Two people who save at the same moment create one value. Eight parallel requests give one success and seven conflicts.
- The cookie is not readable for scripts and is not sent from other sites. The demo reset also needs a header that a foreign page cannot send without permission.
- The demo sign-in stops the start in every environment except `Development` and `Demo`.
- npm and NuGet report no known vulnerability in the packages on 2027-01-01.

## Not checked

- Sign-in with Microsoft Entra ID, because it is described but not built
- Encryption on the way, because the demo runs on one computer without HTTPS
- Limits against many requests. There are none.
- Vulnerabilities in the container images
