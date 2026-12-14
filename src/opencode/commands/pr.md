---
description: Prepare a pull request and open it after the user approves
agent: build
---

Prepare a pull request for the current branch. Extra notes from the user: $ARGUMENTS

1. Find the base branch, then read every commit and the full diff since it.
2. Draft a title under 70 characters and a short body: what changed, why, and how it was tested. Do not claim tests that were not run.
3. Show the draft, the branch and the remote, and ask the user to approve before pushing or opening anything.
4. After approval, push the branch and open the pull request with the gh command, then give its link. If gh is missing or not signed in, say so.
