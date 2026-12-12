using PoApproval.Domain;

namespace PoApproval.Api.Contracts;

// Enums are serialized as strings (configured in Program.cs).
public sealed record PurchaseOrderDto(
    int Id,
    string Number,
    string Description,
    decimal Amount,
    PurchaseOrderStatus Status,
    int RequesterId,
    string RequesterName,
    DateTime CreatedAt);

public sealed record PurchaseOrderDetailsDto(
    int Id,
    string Number,
    string Description,
    decimal Amount,
    PurchaseOrderStatus Status,
    int RequesterId,
    string RequesterName,
    DateTime CreatedAt,
    IReadOnlyList<ApprovalHistoryEntryDto> History);

public sealed record ApprovalHistoryEntryDto(
    int UserId,
    string UserName,
    Role Role,
    Decision Decision,
    string? Comment,
    DateTime DecidedAt);

// No [Required] on Comment: it's optional for approve, and ApprovalPolicy checks it for reject.
public sealed record DecisionRequest(string? Comment);
