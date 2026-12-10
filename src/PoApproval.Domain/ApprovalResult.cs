namespace PoApproval.Domain;

public sealed class ApprovalResult
{
    private ApprovalResult(bool isSuccess, PurchaseOrderStatus? newStatus, ApprovalErrorKind? error, string? message)
    {
        IsSuccess = isSuccess;
        NewStatus = newStatus;
        Error = error;
        Message = message;
    }

    public bool IsSuccess { get; }
    public PurchaseOrderStatus? NewStatus { get; }
    public ApprovalErrorKind? Error { get; }
    public string? Message { get; }

    public static ApprovalResult Success(PurchaseOrderStatus newStatus) =>
        new(true, newStatus, null, null);

    public static ApprovalResult Failure(ApprovalErrorKind error, string message) =>
        new(false, null, error, message);
}
