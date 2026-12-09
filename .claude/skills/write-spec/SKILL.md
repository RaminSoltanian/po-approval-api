---
description: Draft a feature spec in docs/specs/. Use when the user asks to write a spec.
disable-model-invocation: true
argument-hint: [feature description]
---
Write a spec for: $ARGUMENTS

Save it as docs/specs/NN-feature-name.md (next number).
Use exactly these sections:

1. Goal – one or two sentences.
2. Users and roles – who does what.
3. Business rules – numbered, testable, include edge cases.
4. API – endpoints, request/response, error codes.
5. Acceptance criteria – Given / When / Then.
6. Tests – one line per test case, grouped by task.
7. Tasks – 3 to 4 small tasks, each one PR-sized.
8. Out of scope – what we are NOT building.
9. Open questions – anything unclear. Do not guess rules.

Do not write any code. Keep it under 2 pages.