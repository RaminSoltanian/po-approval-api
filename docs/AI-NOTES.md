# AI Notes

Real issues I found while reviewing agent output.

| Date | Task | What the agent did | How I caught it | What I changed |
|---|---|---|---|---|
| 2026-12-09 | Spec 01 | An acceptance criterion said "anyone" gets 409 on an Approved PO, which conflicts with the 403-before-409 error order for Requesters | Reviewed the spec against rule 14 | Changed it to "Mark or Fiona" |
| 2026-12-09 | Spec 01 | Two test names used "WrongRole", which doesn't match the error kinds in rule 16 (Forbidden, WrongStatus, Validation) | Compared the test names to the rules | Renamed them to FailsForbidden |