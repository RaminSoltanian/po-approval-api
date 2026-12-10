using Microsoft.EntityFrameworkCore;
using PoApproval.Domain;

namespace PoApproval.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<ApprovalHistoryEntry> ApprovalHistory => Set<ApprovalHistoryEntry>();
}
