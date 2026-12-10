using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoApproval.Api.Contracts;
using PoApproval.Api.Data;

namespace PoApproval.Api.Controllers;

// X-User-Id is checked by RequireUserFilter before these actions run (401 first).
[ApiController]
[Route("api/purchase-orders")]
public class PurchaseOrdersController(AppDbContext db) : ControllerBase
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
    public async Task<ActionResult<PurchaseOrderDetailsDto>> GetById(int id)
    {
        var po = await db.PurchaseOrders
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

        if (po is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Not found",
                detail: $"Purchase order {id} does not exist.");

        return po;
    }
}
