using PoApproval.Domain;

namespace PoApproval.UnitTests;

public class ApprovalPolicyTests
{
    private static readonly User Alice = new() { Id = 1, Name = "Alice", Role = Role.Requester };
    private static readonly User Mark = new() { Id = 2, Name = "Mark", Role = Role.Manager };
    private static readonly User Fiona = new() { Id = 3, Name = "Fiona", Role = Role.Finance };

    // InlineData can only hold constants, so [Theory] tests pass a Role and map it to the seeded user.
    private static User Approver(Role role) => role switch
    {
        Role.Manager => Mark,
        Role.Finance => Fiona,
        _ => throw new ArgumentOutOfRangeException(nameof(role))
    };

    private static PurchaseOrder Po(decimal amount, PurchaseOrderStatus status, User? requester = null) =>
        new()
        {
            Id = 1,
            Number = "PO-TEST",
            Description = "Test PO",
            Amount = amount,
            Status = status,
            RequesterId = (requester ?? Alice).Id,
            CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };

    private static void AssertSuccess(ApprovalResult result, PurchaseOrderStatus expectedStatus)
    {
        Assert.True(result.IsSuccess);
        Assert.Equal(expectedStatus, result.NewStatus);
        Assert.Null(result.Error);
    }

    private static void AssertFailure(ApprovalResult result, ApprovalErrorKind expectedError)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(expectedError, result.Error);
        Assert.Null(result.NewStatus);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
    }

    // ---------- Approve ----------

    [Fact]
    public void Approve_ManagerSubmittedUnder5000_ReturnsApproved()
    {
        var result = ApprovalPolicy.Approve(Mark, Po(4999.99m, PurchaseOrderStatus.Submitted), null);

        AssertSuccess(result, PurchaseOrderStatus.Approved);
    }

    [Fact]
    public void Approve_ManagerSubmittedExactly5000_ReturnsManagerApproved()
    {
        var result = ApprovalPolicy.Approve(Mark, Po(5000.00m, PurchaseOrderStatus.Submitted), null);

        AssertSuccess(result, PurchaseOrderStatus.ManagerApproved);
    }

    [Fact]
    public void Approve_ManagerSubmittedOver5000_ReturnsManagerApproved()
    {
        var result = ApprovalPolicy.Approve(Mark, Po(12500.00m, PurchaseOrderStatus.Submitted), null);

        AssertSuccess(result, PurchaseOrderStatus.ManagerApproved);
    }

    [Fact]
    public void Approve_FinanceManagerApproved_ReturnsApproved()
    {
        var result = ApprovalPolicy.Approve(Fiona, Po(12500.00m, PurchaseOrderStatus.ManagerApproved), null);

        AssertSuccess(result, PurchaseOrderStatus.Approved);
    }

    [Fact]
    public void Approve_FinanceSubmitted_FailsWrongStatus()
    {
        var result = ApprovalPolicy.Approve(Fiona, Po(1200.00m, PurchaseOrderStatus.Submitted), null);

        AssertFailure(result, ApprovalErrorKind.WrongStatus);
    }

    [Fact]
    public void Approve_ManagerManagerApproved_FailsWrongStatus()
    {
        var result = ApprovalPolicy.Approve(Mark, Po(12500.00m, PurchaseOrderStatus.ManagerApproved), null);

        AssertFailure(result, ApprovalErrorKind.WrongStatus);
    }

    [Fact]
    public void Approve_Requester_FailsForbidden()
    {
        // PO requested by Mark, so only the Requester-role rule applies (not the own-PO rule).
        var result = ApprovalPolicy.Approve(Alice, Po(2000.00m, PurchaseOrderStatus.Submitted, requester: Mark), null);

        AssertFailure(result, ApprovalErrorKind.Forbidden);
    }

    [Fact]
    public void Approve_ManagerOwnPo_FailsForbidden()
    {
        var result = ApprovalPolicy.Approve(Mark, Po(2000.00m, PurchaseOrderStatus.Submitted, requester: Mark), null);

        AssertFailure(result, ApprovalErrorKind.Forbidden);
    }

    [Fact]
    public void Approve_FinanceOwnPo_FailsForbidden()
    {
        var result = ApprovalPolicy.Approve(Fiona, Po(7500.00m, PurchaseOrderStatus.ManagerApproved, requester: Fiona), null);

        AssertFailure(result, ApprovalErrorKind.Forbidden);
    }

    [Theory]
    [InlineData(Role.Manager, PurchaseOrderStatus.Approved)]
    [InlineData(Role.Manager, PurchaseOrderStatus.Rejected)]
    [InlineData(Role.Finance, PurchaseOrderStatus.Approved)]
    [InlineData(Role.Finance, PurchaseOrderStatus.Rejected)]
    public void Approve_FinalStatus_FailsWrongStatus(Role approverRole, PurchaseOrderStatus finalStatus)
    {
        var result = ApprovalPolicy.Approve(Approver(approverRole), Po(800.00m, finalStatus), null);

        AssertFailure(result, ApprovalErrorKind.WrongStatus);
    }

    [Fact]
    public void Approve_OwnPoFinalStatus_FailsForbidden()
    {
        // Own PO (403) and final status (409) both apply; 403 is checked first.
        var result = ApprovalPolicy.Approve(Mark, Po(2000.00m, PurchaseOrderStatus.Approved, requester: Mark), null);

        AssertFailure(result, ApprovalErrorKind.Forbidden);
    }

    [Fact]
    public void Approve_NoComment_Succeeds()
    {
        var result = ApprovalPolicy.Approve(Mark, Po(1200.00m, PurchaseOrderStatus.Submitted), null);

        AssertSuccess(result, PurchaseOrderStatus.Approved);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Approve_BlankComment_Succeeds(string comment)
    {
        var result = ApprovalPolicy.Approve(Mark, Po(1200.00m, PurchaseOrderStatus.Submitted), comment);

        AssertSuccess(result, PurchaseOrderStatus.Approved);
        Assert.Null(result.Comment);
    }

    [Fact]
    public void Approve_CommentExactly500Chars_Succeeds()
    {
        var comment = new string('a', 500);

        var result = ApprovalPolicy.Approve(Mark, Po(1200.00m, PurchaseOrderStatus.Submitted), comment);

        AssertSuccess(result, PurchaseOrderStatus.Approved);
        Assert.Equal(comment, result.Comment);
    }

    [Fact]
    public void Approve_CommentOver500Chars_FailsValidation()
    {
        var result = ApprovalPolicy.Approve(Mark, Po(1200.00m, PurchaseOrderStatus.Submitted), new string('a', 501));

        AssertFailure(result, ApprovalErrorKind.Validation);
    }

    // ---------- Reject ----------

    [Fact]
    public void Reject_ManagerSubmittedWithComment_ReturnsRejected()
    {
        var result = ApprovalPolicy.Reject(Mark, Po(1200.00m, PurchaseOrderStatus.Submitted), "Over budget");

        AssertSuccess(result, PurchaseOrderStatus.Rejected);
        Assert.Equal("Over budget", result.Comment);
    }

    [Fact]
    public void Reject_FinanceManagerApprovedWithComment_ReturnsRejected()
    {
        var result = ApprovalPolicy.Reject(Fiona, Po(12500.00m, PurchaseOrderStatus.ManagerApproved), "Over budget");

        AssertSuccess(result, PurchaseOrderStatus.Rejected);
    }

    [Fact]
    public void Reject_FinanceSubmitted_FailsWrongStatus()
    {
        var result = ApprovalPolicy.Reject(Fiona, Po(1200.00m, PurchaseOrderStatus.Submitted), "Over budget");

        AssertFailure(result, ApprovalErrorKind.WrongStatus);
    }

    [Fact]
    public void Reject_ManagerManagerApproved_FailsWrongStatus()
    {
        var result = ApprovalPolicy.Reject(Mark, Po(12500.00m, PurchaseOrderStatus.ManagerApproved), "Over budget");

        AssertFailure(result, ApprovalErrorKind.WrongStatus);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Reject_BlankComment_FailsValidation(string? comment)
    {
        var result = ApprovalPolicy.Reject(Mark, Po(1200.00m, PurchaseOrderStatus.Submitted), comment);

        AssertFailure(result, ApprovalErrorKind.Validation);
    }

    [Fact]
    public void Reject_CommentExactly500Chars_Succeeds()
    {
        var result = ApprovalPolicy.Reject(Mark, Po(1200.00m, PurchaseOrderStatus.Submitted), new string('a', 500));

        AssertSuccess(result, PurchaseOrderStatus.Rejected);
    }

    [Fact]
    public void Reject_CommentOver500Chars_FailsValidation()
    {
        var result = ApprovalPolicy.Reject(Mark, Po(1200.00m, PurchaseOrderStatus.Submitted), new string('a', 501));

        AssertFailure(result, ApprovalErrorKind.Validation);
    }

    [Fact]
    public void Reject_ManagerOwnPo_FailsForbidden()
    {
        var result = ApprovalPolicy.Reject(Mark, Po(2000.00m, PurchaseOrderStatus.Submitted, requester: Mark), "Over budget");

        AssertFailure(result, ApprovalErrorKind.Forbidden);
    }

    [Fact]
    public void Reject_FinanceOwnPo_FailsForbidden()
    {
        var result = ApprovalPolicy.Reject(Fiona, Po(7500.00m, PurchaseOrderStatus.ManagerApproved, requester: Fiona), "Over budget");

        AssertFailure(result, ApprovalErrorKind.Forbidden);
    }

    [Fact]
    public void Reject_RequesterBlankComment_FailsForbidden()
    {
        // PO requested by Mark, so only the Requester-role rule applies (not the own-PO rule).
        var result = ApprovalPolicy.Reject(Alice, Po(2000.00m, PurchaseOrderStatus.Submitted, requester: Mark), null);

        AssertFailure(result, ApprovalErrorKind.Forbidden);
    }

    [Theory]
    [InlineData(Role.Manager, PurchaseOrderStatus.Approved)]
    [InlineData(Role.Manager, PurchaseOrderStatus.Rejected)]
    [InlineData(Role.Finance, PurchaseOrderStatus.Approved)]
    [InlineData(Role.Finance, PurchaseOrderStatus.Rejected)]
    public void Reject_FinalStatus_FailsWrongStatus(Role approverRole, PurchaseOrderStatus finalStatus)
    {
        var result = ApprovalPolicy.Reject(Approver(approverRole), Po(800.00m, finalStatus), "Over budget");

        AssertFailure(result, ApprovalErrorKind.WrongStatus);
    }
}
