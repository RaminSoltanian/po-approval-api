# 01 – PO approval rules API

## 1. Goal
Let Managers and Finance approve or reject purchase orders (POs) through a back-end API, enforcing who may decide on which PO and recording every decision in an approval history.

## 2. Users and roles
Current user comes from the `X-User-Id` header (demo only, not real auth). Seeded users:

| Id | Name | Role | Can do |
|---|---|---|---|
| 1 | Alice | Requester | View POs. Cannot approve or reject. |
| 2 | Mark | Manager | Approve/reject `Submitted` POs. |
| 3 | Fiona | Finance | Approve/reject `ManagerApproved` POs. |

Seeded POs (fake data; amounts are `decimal`, USD):

| Id | Number | Requester | Amount | Status | Purpose |
|---|---|---|---|---|---|
| 1 | PO-1001 | Alice | 1,200.00 | Submitted | Manager → Approved |
| 2 | PO-1002 | Alice | 5,000.00 | Submitted | Threshold → ManagerApproved |
| 3 | PO-1003 | Alice | 12,500.00 | ManagerApproved | Finance step (1 history entry) |
| 4 | PO-1004 | Alice | 800.00 | Approved | Final status (1 history entry) |
| 5 | PO-1005 | Alice | 3,000.00 | Rejected | Final status (1 history entry) |
| 6 | PO-1006 | Mark | 2,000.00 | Submitted | Manager's own PO |
| 7 | PO-1007 | Fiona | 7,500.00 | ManagerApproved | Finance's own PO (1 history entry) |

Seeded history (fake data):
- PO-1003: Approved by Mark (Manager), no comment.
- PO-1004: Approved by Mark (Manager), no comment.
- PO-1005: Rejected by Mark (Manager), comment "Not in this quarter's budget".
- PO-1007: Approved by Mark (Manager), no comment.

## 3. Business rules
1. Only a Manager may approve a `Submitted` PO.
2. Manager approval of a PO with amount < 5,000.00 sets status to `Approved`.
3. Manager approval of a PO with amount ≥ 5,000.00 sets status to `ManagerApproved` (exactly 5,000.00 counts as ≥).
4. Only Finance may approve a `ManagerApproved` PO; it becomes `Approved`.
5. Reject works like approve: a Manager may reject only `Submitted` POs and Finance only `ManagerApproved` POs. Reject sets status to `Rejected`. Finance acting on a `Submitted` PO, or a Manager on a `ManagerApproved` PO, is a wrong-status error (409) for both approve and reject.
6. Reject requires a comment; null, empty or whitespace-only is invalid. Approve comment is optional. A blank or whitespace-only approve comment is treated as no comment and stored as null.
7. Any comment (approve or reject) may be at most 500 characters; longer is invalid.
8. Nobody may approve or reject a PO where they are the requester (403), for Manager and Finance alike.
9. `Approved` and `Rejected` are final: no further approve or reject.
10. Requesters can never approve or reject.
11. All roles can view all POs.
12. Every successful approve or reject adds one history entry: user, role at time of decision, decision (`Approved`/`Rejected`), comment (optional on approve), date (UTC).
13. A failed approve or reject changes nothing: no status change, no history entry.
14. Errors are checked in this order and the first match wins: 401 → 400 (malformed request body) → 404 → 403 → 409 → 400 (comment rules). Example: Alice (Requester) rejecting with no comment gets 403. A malformed request body (invalid JSON) returns 400 right after the 401 check, before 404/403/409.
15. All rules live in `ApprovalPolicy` (Domain); controllers only call it and map results to HTTP.
16. `ApprovalPolicy` returns a result: either success with the new status and the comment to store, or a failure with an error kind (`Forbidden`, `WrongStatus`, `Validation`) and a message. For approve, a blank or whitespace-only comment is returned as null; otherwise the comment is returned unchanged. For reject, the comment is returned unchanged. It does not throw exceptions for rule failures. Controllers map `Forbidden` → 403, `WrongStatus` → 409, `Validation` → 400.

## 4. API
All errors are ProblemDetails. Every request needs a valid `X-User-Id`.
The OpenAPI document (`/openapi/v1.json`) lists every response in the table below for each endpoint, no more and no fewer.

| Method | Route | Body | Success | Errors |
|---|---|---|---|---|
| GET | `/api/purchase-orders` | – | 200, all POs for every role (no history), ordered by Id | 401 |
| GET | `/api/purchase-orders/{id}` | – | 200, PO with `history[]` ordered by date | 401, 404 |
| POST | `/api/purchase-orders/{id}/approve` | `{ "comment": "optional" }` | 200, updated PO with history | 400, 401, 403, 404, 409 |
| POST | `/api/purchase-orders/{id}/reject` | `{ "comment": "required" }` | 200, updated PO with history | 400, 401, 403, 404, 409 |

PO fields: `id, number, description, amount, status, requesterId, requesterName, createdAt`.
History fields: `userId, userName, role, decision, comment, decidedAt`.

`status`, `role` and `decision` are returned as strings (e.g. `"Rejected"`), not numbers.

Error codes, checked in this order (first match wins):
1. 401 – header missing, not a number, or unknown user
2. 400 – malformed request body (invalid JSON)
3. 404 – PO id does not exist
4. 403 – role cannot approve/reject (Requester), or user is the PO's requester
5. 409 – PO status does not allow this action for the user's role (incl. final statuses)
6. 400 – reject comment missing/blank, or any comment over 500 characters

## 5. Acceptance criteria
- **Given** Mark, **when** he approves PO-1001 (1,200), **then** status is `Approved` and history has 1 entry by Mark.
- **Given** Mark, **when** he approves PO-1002 (5,000), **then** status is `ManagerApproved`.
- **Given** Fiona, **when** she approves PO-1003, **then** status is `Approved` and history has 2 entries.
- **Given** Mark, **when** he rejects PO-1001 with comment "Over budget", **then** status is `Rejected` and the comment is stored.
- **Given** Mark, **when** he rejects PO-1001 without a comment, **then** 400 and nothing changes.
- **Given** Alice, **when** she approves any PO, **then** 403.
- **Given** Mark, **when** he approves or rejects his own PO-1006, **then** 403.
- **Given** Fiona, **when** she approves or rejects her own PO-1007, **then** 403.
- **Given** Alice, **when** she rejects PO-1001 with no comment, **then** 403 (not 400).
- **Given** Mark, **when** he approves PO-1001 with a 501-character comment, **then** 400 and nothing changes.
- **Given** Fiona, **when** she approves or rejects PO-1001 (`Submitted`), **then** 409.
- **Given** Mark, **when** he approves or rejects PO-1003 (`ManagerApproved`), **then** 409.
- **Given** Mark or Fiona, **when** they approve PO-1004 (`Approved`), **then** 409.
- **Given** no or unknown `X-User-Id`, **when** any endpoint is called, **then** 401.

## 6. Tests
**Task 1 – ApprovalPolicy (unit)**
- Approve_ManagerSubmittedUnder5000_ReturnsApproved
- Approve_ManagerSubmittedExactly5000_ReturnsManagerApproved
- Approve_ManagerSubmittedOver5000_ReturnsManagerApproved
- Approve_FinanceManagerApproved_ReturnsApproved
- Approve_FinanceSubmitted_FailsWrongStatus
- Approve_ManagerManagerApproved_FailsWrongStatus
- Approve_Requester_FailsForbidden
- Approve_ManagerOwnPo_FailsForbidden
- Approve_FinanceOwnPo_FailsForbidden
- Approve_FinalStatus_FailsWrongStatus (Approved and Rejected; runs for both Mark and Fiona)
- Approve_OwnPoFinalStatus_FailsForbidden (403 beats 409)
- Approve_NoComment_Succeeds
- Approve_BlankComment_Succeeds ("", "   ")
- Approve_CommentExactly500Chars_Succeeds
- Approve_CommentOver500Chars_FailsValidation
- Reject_ManagerSubmittedWithComment_ReturnsRejected
- Reject_FinanceManagerApprovedWithComment_ReturnsRejected
- Reject_FinanceSubmitted_FailsWrongStatus
- Reject_ManagerManagerApproved_FailsWrongStatus
- Reject_BlankComment_FailsValidation (null, "", "   ")
- Reject_CommentExactly500Chars_Succeeds
- Reject_CommentOver500Chars_FailsValidation
- Reject_ManagerOwnPo_FailsForbidden
- Reject_FinanceOwnPo_FailsForbidden
- Reject_RequesterBlankComment_FailsForbidden (403 beats 400)
- Reject_FinalStatus_FailsWrongStatus (Approved and Rejected; runs for both Mark and Fiona)

**Task 2 – Data and GET endpoints (integration)**
- GetList_ValidUser_Returns200WithSevenSeededPos
- GetList_MissingUserHeader_Returns401
- GetList_UnknownUser_Returns401
- GetList_NonNumericUserHeader_Returns401
- GetById_ExistingPo_Returns200WithHistory
- GetById_UnknownId_Returns404

**Task 3 – Approve and reject endpoints (integration)**
- Approve_ManagerUnder5000_Returns200ApprovedAndSavesHistory
- Approve_Manager5000_Returns200ManagerApproved
- Approve_FinanceManagerApproved_Returns200Approved
- Approve_Requester_Returns403
- Approve_ManagerOwnPo_Returns403 (Mark, PO-1006)
- Approve_FinanceOwnPo_Returns403 (Fiona, PO-1007)
- Approve_WrongStatus_Returns409
- Approve_UnknownId_Returns404
- Approve_UnknownUser_Returns401
- Approve_UnknownUserWithInvalidBody_Returns401 (unknown user plus malformed JSON body: 401, not 400, per rule 14)
- Approve_ManagerMalformedBody_Returns400 (Mark, PO-1001, malformed JSON body: 400 ProblemDetails, status unchanged)
- Approve_CommentOver500Chars_Returns400
- Approve_BlankComment_Returns200AndStoresNullComment
- Reject_WithComment_Returns200RejectedAndSavesHistory
- Reject_MissingComment_Returns400AndNoHistory
- Reject_ManagerOwnPo_Returns403 (Mark, PO-1006)
- Reject_FinanceOwnPo_Returns403 (Fiona, PO-1007)
- Reject_RequesterMissingComment_Returns403
- Reject_FinanceSubmitted_Returns409
- Reject_UnknownId_Returns404
- Reject_FinalStatus_Returns409

**Task 4 – OpenAPI contract (integration)**
- GetOpenApiDocument_Endpoint_ListsExactlySpecResponseCodes (one row per endpoint in §4: exactly the Success and Errors codes, no more and no fewer)
- GetOpenApiDocument_ErrorResponses_UseProblemJsonContentType (one row per endpoint in §4: every error code uses only application/problem+json)

Integration tests use a fresh SQLite database per test (no shared state between tests).

## 7. Tasks
1. **ApprovalPolicy** – Domain entities (User, PurchaseOrder, ApprovalHistoryEntry, Role/Status/Decision enums) and `ApprovalPolicy` with Task 1 unit tests.
2. **Data + GET** – EF Core SQLite DbContext, seed data above, `X-User-Id` user lookup, GET list and GET by id (AsNoTracking), Task 2 integration tests.
3. **Approve + reject** – POST endpoints calling `ApprovalPolicy`, saving status and history in one SaveChanges, Task 3 integration tests, update `.http` file.
4. **OpenAPI contract** – `ProducesResponseType` attributes on `PurchaseOrdersController` so `/openapi/v1.json` lists the §4 responses; response metadata only, no behaviour change; Task 4 integration tests.

## 8. Out of scope
Creating or editing POs, UI, real authentication, paging/filtering/sorting, multi-currency, notifications, concurrent approvals.

**Next steps (later spec):** handle concurrent approvals – two approvers acting on the same PO at the same time (e.g. optimistic concurrency with a row version, returning 409).

## 9. Open questions
None. All questions from the first draft were answered on 2026-12-09.
