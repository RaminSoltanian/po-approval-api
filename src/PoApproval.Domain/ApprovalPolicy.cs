namespace PoApproval.Domain;

public static class ApprovalPolicy
{
    public const decimal FinanceThreshold = 5000.00m;
    public const int MaxCommentLength = 500;

    public static ApprovalResult Approve(User user, PurchaseOrder purchaseOrder, string? comment)
    {
        var failure = CheckCanDecide(user, purchaseOrder);
        if (failure is not null)
            return failure;

        // Rule 6: a blank approve comment is treated as no comment and stored as null.
        var commentToStore = string.IsNullOrWhiteSpace(comment) ? null : comment;

        if (commentToStore is not null && commentToStore.Length > MaxCommentLength)
            return ApprovalResult.Failure(ApprovalErrorKind.Validation, CommentTooLongMessage);

        if (user.Role == Role.Finance)
            return ApprovalResult.Success(PurchaseOrderStatus.Approved, commentToStore);

        return purchaseOrder.Amount >= FinanceThreshold
            ? ApprovalResult.Success(PurchaseOrderStatus.ManagerApproved, commentToStore)
            : ApprovalResult.Success(PurchaseOrderStatus.Approved, commentToStore);
    }

    public static ApprovalResult Reject(User user, PurchaseOrder purchaseOrder, string? comment)
    {
        var failure = CheckCanDecide(user, purchaseOrder);
        if (failure is not null)
            return failure;

        if (string.IsNullOrWhiteSpace(comment))
            return ApprovalResult.Failure(ApprovalErrorKind.Validation, "A comment is required to reject a purchase order.");

        if (comment.Length > MaxCommentLength)
            return ApprovalResult.Failure(ApprovalErrorKind.Validation, CommentTooLongMessage);

        return ApprovalResult.Success(PurchaseOrderStatus.Rejected, comment);
    }

    private static readonly string CommentTooLongMessage =
        $"Comment must be at most {MaxCommentLength} characters.";

    // Checks shared by approve and reject, in rule 14 order: Forbidden, then WrongStatus.
    private static ApprovalResult? CheckCanDecide(User user, PurchaseOrder purchaseOrder)
    {
        if (user.Role is not (Role.Manager or Role.Finance))
            return ApprovalResult.Failure(ApprovalErrorKind.Forbidden, "Only a Manager or Finance user can approve or reject purchase orders.");

        if (purchaseOrder.RequesterId == user.Id)
            return ApprovalResult.Failure(ApprovalErrorKind.Forbidden, "You cannot approve or reject your own purchase order.");

        var requiredStatus = user.Role == Role.Manager
            ? PurchaseOrderStatus.Submitted
            : PurchaseOrderStatus.ManagerApproved;

        if (purchaseOrder.Status != requiredStatus)
            return ApprovalResult.Failure(
                ApprovalErrorKind.WrongStatus,
                $"A {user.Role} can only act on {requiredStatus} purchase orders; this one is {purchaseOrder.Status}.");

        return null;
    }
}
