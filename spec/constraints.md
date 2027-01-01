# Constraints

The software architect asks these questions before proposing a solution. Answers are added here through a pull request. An open question stays open until a person answers it.

| Topic | Question | Answer |
|---|---|---|
| Users | How many people use the product, and how many at the same time? | open |
| Operation | Who runs it, and who is on call? | open. The example is only run locally. |
| Hosting | Where may the application and its data live? | Microsoft Azure is the target. The region is open. |
| Existing systems | What does it have to connect to? | None for the example. |
| Identity | Which identity provider is in use? | Microsoft Entra ID in production, a demo sign-in locally |
| Budget | Which range is available for building and running it? | open |
| Skills | What can the team maintain? | React with TypeScript, C# on .NET, Python, PostgreSQL, Bicep |
| Availability | How long may it be unavailable? | open |
| Data protection | Which personal data is processed, for what purpose and for how long? | Names and roles of project members, see the requirements. The retention time is open. |
| Works council | Does co-determination apply? | open. Key figures are shown per activity, never per person. |
| Life span | How long will the solution be used? | open |
| Exit | How do we leave the chosen platform? | Containers and PostgreSQL run elsewhere, too. The rest is open. |
