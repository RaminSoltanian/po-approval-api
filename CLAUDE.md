# PO Approval API

A small back-end API for purchase order (PO) approvals.
Managers approve POs. POs of $5,000 or more also need Finance approval.
No UI. Use the .http file or the tests to try it.

## Stack
- .NET 10, ASP.NET Core Web API (controllers)
- EF Core with SQLite
- Tests: xUnit, WebApplicationFactory (Microsoft.AspNetCore.Mvc.Testing)

## Structure
- src/PoApproval.Domain – entities and business rules (ApprovalPolicy). No EF Core, no HTTP.
- src/PoApproval.Api – controllers, EF Core DbContext, seed data
- tests/PoApproval.UnitTests – unit tests for the Domain
- tests/PoApproval.IntegrationTests – API tests with WebApplicationFactory
- docs/specs/ – feature specs. Always read the spec before starting a task.
- docs/AI-NOTES.md – agent mistakes caught in review

## Commands
- Build: dotnet build
- Test: dotnet test
- Run API: dotnet run --project src/PoApproval.Api
- Try the API: src/PoApproval.Api/PoApproval.Api.http (OpenAPI document at /openapi/v1.json in Development)

## Domain
- Roles: Requester, Manager, Finance
- Statuses: Submitted, ManagerApproved, Approved, Rejected
- The current user comes from the X-User-Id header (demo only, not real auth)
- Seed data: 3 users (Alice = Requester, Mark = Manager, Fiona = Finance) and about 6 POs

## Rules for the agent
- Do only the task I give you. Do not change files outside the task.
- Never edit, delete or skip tests to make them pass. If a test looks wrong, stop and tell me.
- Write only the test cases listed in the spec. Suggest missing cases, do not add them.
- Do not add NuGet packages without asking me first. Use only packages that exist.
- Money is always decimal, never double or float.
- Business rules go in ApprovalPolicy in the Domain project, not in controllers.
- Role and status checks are enforced in the API.
- Return errors as ProblemDetails: 400 validation, 401 unknown user, 403 wrong role, 404 not found, 409 wrong status.
- Use AsNoTracking() for read-only queries.
- Use fake seed data only. No real names, emails, secrets or connection strings in code or prompts.
- Keep changes small. When done, list the files you changed and run dotnet test.