---
description: Run the project's tests, or write tests for the code you name
agent: build
---

Request: $ARGUMENTS

If the request names code, write focused tests for it in the project's existing test style, covering normal use, edge cases and errors, then run them. If it names nothing, find and run the project's existing tests.

If a test fails, decide whether the test or the code is wrong and fix the one that is wrong. Never weaken a test to make it pass. Finish with the command you ran and its result.
