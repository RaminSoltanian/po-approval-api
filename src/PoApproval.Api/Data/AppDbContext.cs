using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PoApproval.Domain;

namespace PoApproval.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<ApprovalHistoryEntry> ApprovalHistory => Set<ApprovalHistoryEntry>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // All dates are UTC. SQLite does not keep DateTimeKind, so mark values as UTC when read.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.Name).IsRequired().HasMaxLength(100);
            user.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<PurchaseOrder>(po =>
        {
            po.Property(p => p.Number).IsRequired().HasMaxLength(20);
            po.HasIndex(p => p.Number).IsUnique();
            po.Property(p => p.Description).IsRequired().HasMaxLength(200);
            po.Property(p => p.Amount).HasPrecision(18, 2);
            po.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
            po.HasOne(p => p.Requester)
                .WithMany()
                .HasForeignKey(p => p.RequesterId)
                .OnDelete(DeleteBehavior.Restrict);
            po.HasMany(p => p.History)
                .WithOne()
                .HasForeignKey(h => h.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ApprovalHistoryEntry>(entry =>
        {
            entry.Property(h => h.Role).HasConversion<string>().HasMaxLength(20);
            entry.Property(h => h.Decision).HasConversion<string>().HasMaxLength(20);
            entry.Property(h => h.Comment).HasMaxLength(ApprovalPolicy.MaxCommentLength);
            entry.HasOne(h => h.User)
                .WithMany()
                .HasForeignKey(h => h.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        SeedData.Apply(modelBuilder);
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        toDb => toDb,
        fromDb => DateTime.SpecifyKind(fromDb, DateTimeKind.Utc));
}
