---
description: Review the current change before commit. Use when asked to review a diff.
disable-model-invocation: true
---
Review the output of `git diff` and `git diff --staged` against the spec in docs/specs/.

Check:
- Does the change match the task in the spec? Anything extra?
- Were any test files changed, deleted or skipped? Flag it.
- Any new NuGet packages? Confirm they are real and were approved.
- Files changed outside the task?
- Money uses decimal. Business rules are in ApprovalPolicy, not controllers.
- Role and status checks are in the API. Errors use ProblemDetails.
- Any secrets, real data or connection strings?

List problems with file and line. Do not fix anything.