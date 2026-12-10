namespace PoApproval.Domain;

public class PurchaseOrder
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public PurchaseOrderStatus Status { get; set; }
    public int RequesterId { get; set; }
    public User? Requester { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<ApprovalHistoryEntry> History { get; set; } = [];
}
