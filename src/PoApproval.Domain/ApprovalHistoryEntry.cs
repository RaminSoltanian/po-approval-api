namespace PoApproval.Domain;

public class ApprovalHistoryEntry
{
    public int Id { get; set; }
    public int PurchaseOrderId { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public Role Role { get; set; }
    public Decision Decision { get; set; }
    public string? Comment { get; set; }
    public DateTime DecidedAt { get; set; }
}
