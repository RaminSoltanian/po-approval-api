namespace PoApproval.Domain;

public sealed class ApprovalResult
{
    private ApprovalResult(bool isSuccess, PurchaseOrderStatus? newStatus, string? comment, ApprovalErrorKind? error, string? message)
    {
        IsSuccess = isSuccess;
        NewStatus = newStatus;
        Comment = comment;
        Error = error;
        Message = message;
    }

    public bool IsSuccess { get; }
    public PurchaseOrderStatus? NewStatus { get; }
    public ApprovalErrorKind? Error { get; }
    public string? Message { get; }

    // The comment to store on success (spec rule 16). Null on failure.
    public string? Comment { get; }

    public static ApprovalResult Success(PurchaseOrderStatus newStatus, string? comment) =>
        new(true, newStatus, comment, null, null);

    public static ApprovalResult Failure(ApprovalErrorKind error, string message) =>
        new(false, null, null, error, message);
}
