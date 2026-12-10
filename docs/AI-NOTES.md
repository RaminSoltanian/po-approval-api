# AI Notes

Real issues I found while reviewing agent output.

| Date | Task | What the agent did | How I caught it | What I changed |
|---|---|---|---|---|
| 2026-12-09 | Spec 01 | An acceptance criterion said "anyone" gets 409 on an Approved PO, which conflicts with the 403-before-409 error order for Requesters | Reviewed the spec against rule 14 | Changed it to "Mark or Fiona" |
| 2026-12-09 | Spec 01 | Two test names used "WrongRole", which doesn't match the error kinds in rule 16 (Forbidden, WrongStatus, Validation) | Compared the test names to the rules | Renamed them to FailsForbidden |
| 2026-12-10 | Task 1 | Left the "blank approve comment is stored as null" rule to the controller, which conflicts with spec rule 15 (all rules in ApprovalPolicy) | `/review-change` flagged it; I checked it against the spec | Updated spec rule 16 and the tests first, then made ApprovalResult return the comment to store |
| 2026-12-10 | Task 2/3 | The X-User-Id filter ran after ASP.NET body validation, so an unknown user with a bad request body would get 400 instead of 401 (breaks rule 14) | My review of the Task 2 code | Added a failing test in Task 3 (`Approve_UnknownUserWithInvalidBody_Returns401`), then moved the filter to run first |
| 2026-12-10 | Task 3 | Spec rule 14 didn't cover malformed request bodies, so a bad body returned 400 before 404/403 with no rule saying whether that's right | `/review-change` flagged it | Decided malformed body = 400 right after 401, updated the spec, and added a test that documents it |