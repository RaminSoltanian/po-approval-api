using PoApproval.Domain;

namespace PoApproval.Api.Contracts;

// Response shapes from spec 01, section 4. Enums are serialized as strings.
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
