using Microsoft.EntityFrameworkCore;
using PoApproval.Domain;

namespace PoApproval.Api.Data;

// Fake demo data from spec 01, section 2. Dates are fixed so the model does not change between runs.
internal static class SeedData
{
    public const int AliceId = 1;
    public const int MarkId = 2;
    public const int FionaId = 3;

    public static void Apply(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasData(
            new User { Id = AliceId, Name = "Alice", Role = Role.Requester },
            new User { Id = MarkId, Name = "Mark", Role = Role.Manager },
            new User { Id = FionaId, Name = "Fiona", Role = Role.Finance });

        modelBuilder.Entity<PurchaseOrder>().HasData(
            Po(1, "PO-1001", "Office chairs", 1200.00m, PurchaseOrderStatus.Submitted, AliceId, Utc(2026, 11, 2)),
            Po(2, "PO-1002", "Laptops for new hires", 5000.00m, PurchaseOrderStatus.Submitted, AliceId, Utc(2026, 11, 3)),
            Po(3, "PO-1003", "Conference room AV system", 12500.00m, PurchaseOrderStatus.ManagerApproved, AliceId, Utc(2026, 11, 4)),
            Po(4, "PO-1004", "Printer toner", 800.00m, PurchaseOrderStatus.Approved, AliceId, Utc(2026, 11, 5)),
            Po(5, "PO-1005", "Team offsite catering", 3000.00m, PurchaseOrderStatus.Rejected, AliceId, Utc(2026, 11, 6)),
            Po(6, "PO-1006", "Standing desks", 2000.00m, PurchaseOrderStatus.Submitted, MarkId, Utc(2026, 11, 9)),
            Po(7, "PO-1007", "Accounting software licences", 7500.00m, PurchaseOrderStatus.ManagerApproved, FionaId, Utc(2026, 11, 10)));

        modelBuilder.Entity<ApprovalHistoryEntry>().HasData(
            ByMark(1, purchaseOrderId: 3, Decision.Approved, comment: null, Utc(2026, 11, 5)),
            ByMark(2, purchaseOrderId: 4, Decision.Approved, comment: null, Utc(2026, 11, 6)),
            ByMark(3, purchaseOrderId: 5, Decision.Rejected, "Not in this quarter's budget", Utc(2026, 11, 7)),
            ByMark(4, purchaseOrderId: 7, Decision.Approved, comment: null, Utc(2026, 11, 11)));
    }

    private static PurchaseOrder Po(
        int id, string number, string description, decimal amount,
        PurchaseOrderStatus status, int requesterId, DateTime createdAt) =>
        new()
        {
            Id = id,
            Number = number,
            Description = description,
            Amount = amount,
            Status = status,
            RequesterId = requesterId,
            CreatedAt = createdAt
        };

    private static ApprovalHistoryEntry ByMark(
        int id, int purchaseOrderId, Decision decision, string? comment, DateTime decidedAt) =>
        new()
        {
            Id = id,
            PurchaseOrderId = purchaseOrderId,
            UserId = MarkId,
            Role = Role.Manager,
            Decision = decision,
            Comment = comment,
            DecidedAt = decidedAt
        };

    private static DateTime Utc(int year, int month, int day) =>
        new(year, month, day, 9, 0, 0, DateTimeKind.Utc);
}
