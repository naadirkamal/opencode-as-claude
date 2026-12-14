---
description: Check code for security problems without editing it
agent: reviewer
subagent: true
---

Do a security review of: $ARGUMENTS

If nothing is named, review the uncommitted git changes, or the main source files if there are none.

Look for injection (SQL, shell, HTML), missing login or permission checks, hard-coded secrets, unsafe file paths, unsafe deserialization and leaked personal data. Report only problems with a realistic way to exploit them. Never print a secret's full value.
