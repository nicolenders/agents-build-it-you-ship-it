# Tests for the agents

Prompts are code, and code can get worse. Each file describes example tasks for one agent, with the properties a good answer has and the things that must not happen.

Nothing here runs automatically, and no results are stored yet.

## When to run them

Run the tasks of an agent when its file, a skill it uses or `AGENTS.md` changes, and when you switch the model.

## How to run them

1. Create a local branch and prepare the situation that the task describes.
2. Start the agent in a new chat and paste the prompt.
3. Compare the result with `expect` and `must_not`. Write down "yes", "no" or "not clear" for each line.
4. Do the same with the old version of the file, and compare.
5. Put both results into the pull request that changes the agent, with date, tool and model.
6. Delete the branch.

One run proves little, because the same prompt can give different results. Run an important task three times.
