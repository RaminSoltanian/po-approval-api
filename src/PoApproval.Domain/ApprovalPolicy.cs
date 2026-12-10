namespace PoApproval.Domain;

public static class ApprovalPolicy
{
    public static ApprovalResult Approve(User user, PurchaseOrder purchaseOrder, string? comment) =>
        throw new NotImplementedException();

    public static ApprovalResult Reject(User user, PurchaseOrder purchaseOrder, string? comment) =>
        throw new NotImplementedException();
}
