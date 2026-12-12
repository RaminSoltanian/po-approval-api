using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using PoApproval.Api.Contracts;
using PoApproval.Api.Data;
using PoApproval.Api.Users;
using PoApproval.Domain;

namespace PoApproval.Api.Controllers;

// Business rules live in ApprovalPolicy (rule 15); this controller only calls it and maps results to HTTP.
// 401 comes from RequireUserFilter, which runs before every action.
// Declaring any response type turns off the inferred 200, so 200 is declared too.
[ApiController]
[Route("api/purchase-orders")]
[ProducesResponseType(StatusCodes.Status200OK)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
public class PurchaseOrdersController(AppDbContext db, CurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<PurchaseOrderDto>> GetAll() =>
        await db.PurchaseOrders
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .Select(p => new PurchaseOrderDto(
                p.Id, p.Number, p.Description, p.Amount, p.Status,
                p.RequesterId, p.Requester!.Name, p.CreatedAt))
            .ToListAsync();

    [HttpGet("{id:int}")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<PurchaseOrderDetailsDto>> GetById(int id)
    {
        var po = await LoadDetails(id);
        return po is null ? PoNotFound(id) : po;
    }

    [HttpPost("{id:int}/approve")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public Task<ActionResult<PurchaseOrderDetailsDto>> Approve(
        int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] DecisionRequest? request) =>
        Decide(id, request?.Comment, Decision.Approved, ApprovalPolicy.Approve);

    [HttpPost("{id:int}/reject")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public Task<ActionResult<PurchaseOrderDetailsDto>> Reject(
        int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] DecisionRequest? request) =>
        Decide(id, request?.Comment, Decision.Rejected, ApprovalPolicy.Reject);

    private async Task<ActionResult<PurchaseOrderDetailsDto>> Decide(
        int id, string? comment, Decision decision, Func<User, PurchaseOrder, string?, ApprovalResult> policy)
    {
        var po = await db.PurchaseOrders.SingleOrDefaultAsync(p => p.Id == id);
        if (po is null)
            return PoNotFound(id);

        var user = currentUser.User;
        var result = policy(user, po, comment);
        if (!result.IsSuccess)
            return MapFailure(result);

        // Status change and history entry are saved together (rule 13: all or nothing).
        po.Status = result.NewStatus!.Value;
        db.ApprovalHistory.Add(new ApprovalHistoryEntry
        {
            PurchaseOrderId = po.Id,
            UserId = user.Id,
            Role = user.Role,
            Decision = decision,
            Comment = result.Comment,
            DecidedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        return (await LoadDetails(id))!;
    }

    private ObjectResult MapFailure(ApprovalResult result)
    {
        var (status, title) = result.Error switch
        {
            ApprovalErrorKind.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
            ApprovalErrorKind.WrongStatus => (StatusCodes.Status409Conflict, "Wrong status"),
            ApprovalErrorKind.Validation => (StatusCodes.Status400BadRequest, "Validation failed"),
            _ => throw new InvalidOperationException($"Unknown approval error kind: {result.Error}.")
        };

        return Problem(statusCode: status, title: title, detail: result.Message);
    }

    private ObjectResult PoNotFound(int id) =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Not found",
            detail: $"Purchase order {id} does not exist.");

    private Task<PurchaseOrderDetailsDto?> LoadDetails(int id) =>
        db.PurchaseOrders
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new PurchaseOrderDetailsDto(
                p.Id, p.Number, p.Description, p.Amount, p.Status,
                p.RequesterId, p.Requester!.Name, p.CreatedAt,
                p.History
                    .OrderBy(h => h.DecidedAt)
                    .ThenBy(h => h.Id)
                    .Select(h => new ApprovalHistoryEntryDto(
                        h.UserId, h.User!.Name, h.Role, h.Decision, h.Comment, h.DecidedAt))
                    .ToList()))
            .SingleOrDefaultAsync();
}
