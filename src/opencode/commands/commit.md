---
description: Review the changes and make a git commit with a clear message
agent: build
---

Create a git commit for the current changes. Extra notes from the user: $ARGUMENTS

1. Run git status, git diff and git diff --staged, and look at the recent commit messages for the project's style.
2. If this is not a git repository or there is nothing to commit, say so and stop.
3. Do not stage secrets such as .env files, keys or credentials. Warn the user if you see any.
4. If files are already staged, commit only those. Otherwise stage the files that belong to this change by name.
5. Write a short message that says why the change was made.
6. Run git status afterwards to confirm. Do not push, amend or skip hooks.
