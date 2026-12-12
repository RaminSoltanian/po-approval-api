# PO Approval API

![CI](https://github.com/raminsoltanian/po-approval-api/actions/workflows/ci.yml/badge.svg)

A small .NET 10 Web API for purchase order (PO) approvals.

I built it with Claude Code to show how I work with AI coding agents: **spec first, tests first, small tasks, and I review every change before it merges.** The commit history and pull requests show each step.

## What it does

Managers and Finance approve or reject purchase orders. Every decision is saved in an approval history.

- A Manager approves `Submitted` POs. Under $5,000 → `Approved`. $5,000 or more → `ManagerApproved`.
- Finance approves only `ManagerApproved` POs → `Approved`.
- Reject works the same way and needs a comment (max 500 characters).
- Requesters can never approve or reject, and nobody can act on their own PO.
- `Approved` and `Rejected` are final.
- All rules live in one plain C# class, `ApprovalPolicy`. Controllers only call it and map the result to HTTP.

The full rules are in [docs/specs/01-approval-rules.md](docs/specs/01-approval-rules.md).

## Tech stack

- .NET 10, ASP.NET Core Web API (controllers)
- EF Core with SQLite
- xUnit and WebApplicationFactory
- GitHub Actions (build and test on every PR)
- Claude Code (AI coding agent)

## Run it

You need the .NET 10 SDK.

```bash
git clone https://github.com/raminsoltanian/po-approval-api.git
cd po-approval-api
dotnet test
dotnet run --project src/PoApproval.Api
```

The API runs at `http://localhost:5021`. Try it with [src/PoApproval.Api/PoApproval.Api.http](src/PoApproval.Api/PoApproval.Api.http) (Visual Studio, or VS Code with the REST Client extension). The requests are meant to run top to bottom.

Every request needs an `X-User-Id` header. This is a demo shortcut, not real authentication. Seeded users:

| Id | User | Role |
|---|---|---|
| 1 | Alice | Requester |
| 2 | Mark | Manager |
| 3 | Fiona | Finance |

The database is a local file, `po-approval.db`, with 7 seeded POs. Delete it to reset the data.

## Try it (happy path)

Start the API first (`dotnet run --project src/PoApproval.Api`), then run these from a second terminal. The examples use `curl` in Bash (Git Bash, macOS or Linux). Responses are shortened.

**1. List all POs (as Alice)**

```bash
curl http://localhost:5021/api/purchase-orders -H "X-User-Id: 1"
```

```json
[
  { "id": 1, "number": "PO-1001", "description": "Office chairs", "amount": 1200.0, "status": "Submitted", "requesterName": "Alice", ... },
  { "id": 2, "number": "PO-1002", "description": "Laptops for new hires", "amount": 5000.0, "status": "Submitted", "requesterName": "Alice", ... },
  ...
]
```

**2. Mark (Manager) approves PO-1001, which is under $5,000, so it's fully approved**

```bash
curl -X POST http://localhost:5021/api/purchase-orders/1/approve \
  -H "X-User-Id: 2" -H "Content-Type: application/json" \
  -d '{ "comment": "Looks good" }'
```

```json
{
  "id": 1, "number": "PO-1001", "amount": 1200.0, "status": "Approved",
  "history": [
    { "userName": "Mark", "role": "Manager", "decision": "Approved", "comment": "Looks good", ... }
  ]
}
```

**3. PO-1002 is $5,000, so it needs Mark and then Fiona (Finance)**

```bash
# Mark approves: status becomes ManagerApproved
curl -X POST http://localhost:5021/api/purchase-orders/2/approve \
  -H "X-User-Id: 2" -H "Content-Type: application/json" -d '{ }'

# Fiona approves: status becomes Approved
curl -X POST http://localhost:5021/api/purchase-orders/2/approve \
  -H "X-User-Id: 3" -H "Content-Type: application/json" -d '{ }'
```

```json
{
  "id": 2, "number": "PO-1002", "amount": 5000.0, "status": "Approved",
  "history": [
    { "userName": "Mark", "role": "Manager", "decision": "Approved", "comment": null, ... },
    { "userName": "Fiona", "role": "Finance", "decision": "Approved", "comment": null, ... }
  ]
}
```

To run these again, stop the API, delete `po-approval.db`, and start it again.

## API

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/purchase-orders` | List all POs |
| GET | `/api/purchase-orders/{id}` | One PO with its approval history |
| POST | `/api/purchase-orders/{id}/approve` | Approve. Body: `{ "comment": "optional" }` |
| POST | `/api/purchase-orders/{id}/reject` | Reject. Body: `{ "comment": "required" }` |

Errors are ProblemDetails, checked in this order: **401** unknown user → **400** malformed body → **404** PO not found → **403** wrong role or own PO → **409** wrong status → **400** comment rules.

## Tests

65 test runs, all written before the code:

- **35 unit tests** for `ApprovalPolicy`: the $5,000 edge case, self-approval, wrong status, comment rules, final statuses, and error order.
- **30 integration tests** with WebApplicationFactory and a fresh in-memory SQLite database per test: GET endpoints, approve and reject flows, saved history, and every error code.

## How I built it with AI

### My agent setup
- [CLAUDE.md](CLAUDE.md): project rules the agent reads every session. For example: never change tests to make them pass, no new packages without asking, money is always `decimal`, business rules only in `ApprovalPolicy`.
- Three skills in [.claude/skills](.claude/skills):
  - `/write-spec`: drafts a spec in a fixed format and lists open questions instead of guessing.
  - `/write-tests`: writes only the tests listed in the spec, plus empty stubs so they compile. Suggests missing cases but doesn't add them.
  - `/review-change`: reviews the diff against the spec and lists problems without fixing them.

### My workflow for each task
1. **Spec:** Claude drafts it with `/write-spec`. I answer its open questions, then review and fix the spec.
2. **Tests:** Claude writes them with `/write-tests`. I review them and decide on its suggestions. I commit them while they fail.
3. **Code:** Claude implements one small task and doesn't change any test.
4. **Review:** I read every changed line, and I also run `/review-change` in a fresh session.
5. **PR:** one PR per task, merged with a merge commit so the test-first history stays visible.

### What review caught
Real issues are logged in [docs/AI-NOTES.md](docs/AI-NOTES.md). For example:
- A blank-comment rule had been left to the controller, which broke the "all rules in `ApprovalPolicy`" rule. Fixed test-first.
- The user check ran after ASP.NET body validation, so an unknown user could get 400 instead of 401. Found in my review, then fixed with a failing test first.
- The spec didn't say how to handle malformed request bodies. Found by `/review-change`. I decided the rule and documented it with a test.

## Changes

### 2026-12-12 – OpenAPI contract lists error responses ([PR #6](https://github.com/RaminSoltanian/po-approval-api/pull/6))
The contract listed only 200 for every endpoint, so the UI couldn't generate types for errors. I added the error codes to spec §4, wrote a failing contract test, then added `ProducesResponseType` attributes (no behaviour change). The review caught an out-of-scope comment cleanup, which I reverted.

## Known limitations

- `X-User-Id` is a demo shortcut, not real authentication.
- SQLite returns decimals without trailing zeros (for example `3000.0`).
- The database is created with `EnsureCreated` and has no migrations. Delete `po-approval.db` if the model changes.
- Two approvers acting on the same PO at the same time is not handled yet.

## Project structure

```
po-approval-api/
├── CLAUDE.md
├── .claude/skills/             (write-spec, write-tests, review-change)
├── .github/workflows/ci.yml
├── docs/
│   ├── specs/01-approval-rules.md
│   └── AI-NOTES.md
├── src/
│   ├── PoApproval.Domain/      (entities, ApprovalPolicy)
│   └── PoApproval.Api/         (controllers, EF Core, seed data, .http file)
└── tests/
    ├── PoApproval.UnitTests/
    └── PoApproval.IntegrationTests/
```
