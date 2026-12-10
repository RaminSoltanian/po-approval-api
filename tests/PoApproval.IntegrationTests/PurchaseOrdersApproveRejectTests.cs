using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace PoApproval.IntegrationTests;

// Spec 01, Task 3 – Approve and reject endpoints.
public class PurchaseOrdersApproveRejectTests : IDisposable
{
    private const string UserHeader = "X-User-Id";
    private const string AliceId = "1";   // Requester
    private const string MarkId = "2";    // Manager
    private const string FionaId = "3";   // Finance
    private const string UnknownUserId = "999";

    private readonly PoApprovalApiFactory _factory = new();
    private readonly HttpClient _client;

    public PurchaseOrdersApproveRejectTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    // ---------- Approve ----------

    [Fact]
    public async Task Approve_ManagerUnder5000_Returns200ApprovedAndSavesHistory()
    {
        // PO-1001: 1,200.00, Submitted, no history.
        var before = DateTime.UtcNow;
        var response = await Approve(1, MarkId, "Looks good");
        var after = DateTime.UtcNow;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var po = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, po.GetProperty("id").GetInt32());
        Assert.Equal("Approved", po.GetProperty("status").GetString());
        AssertSingleEntry(po, userId: 2, "Mark", "Manager", "Approved", "Looks good", before, after);

        // Saved, not only returned.
        var saved = await GetPo(1);
        Assert.Equal("Approved", saved.GetProperty("status").GetString());
        AssertSingleEntry(saved, userId: 2, "Mark", "Manager", "Approved", "Looks good", before, after);
    }

    [Fact]
    public async Task Approve_Manager5000_Returns200ManagerApproved()
    {
        // PO-1002: exactly 5,000.00, Submitted.
        var response = await Approve(2, MarkId, comment: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var po = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ManagerApproved", po.GetProperty("status").GetString());
        var entry = Assert.Single(po.GetProperty("history").EnumerateArray());
        Assert.Equal("Manager", entry.GetProperty("role").GetString());
        Assert.Equal("Approved", entry.GetProperty("decision").GetString());

        var saved = await GetPo(2);
        Assert.Equal("ManagerApproved", saved.GetProperty("status").GetString());
        Assert.Equal(1, saved.GetProperty("history").GetArrayLength());
    }

    [Fact]
    public async Task Approve_FinanceManagerApproved_Returns200Approved()
    {
        // PO-1003: 12,500.00, ManagerApproved, 1 history entry (Mark).
        var response = await Approve(3, FionaId, comment: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var po = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Approved", po.GetProperty("status").GetString());
        var history = po.GetProperty("history").EnumerateArray().ToList();
        Assert.Equal(2, history.Count);
        Assert.Equal(2, history[0].GetProperty("userId").GetInt32());
        Assert.Equal(3, history[1].GetProperty("userId").GetInt32());
        Assert.Equal("Fiona", history[1].GetProperty("userName").GetString());
        Assert.Equal("Finance", history[1].GetProperty("role").GetString());
        Assert.Equal("Approved", history[1].GetProperty("decision").GetString());

        var saved = await GetPo(3);
        Assert.Equal("Approved", saved.GetProperty("status").GetString());
        Assert.Equal(2, saved.GetProperty("history").GetArrayLength());
    }

    [Fact]
    public async Task Approve_Requester_Returns403()
    {
        // PO-1006 is Mark's, so Alice fails only on her role, not on being the requester.
        var response = await Approve(6, AliceId, comment: null);

        await AssertProblemDetails(response, HttpStatusCode.Forbidden);
        await AssertUnchanged(6, "Submitted", historyCount: 0);
    }

    [Fact]
    public async Task Approve_ManagerOwnPo_Returns403()
    {
        // PO-1006: Mark's own PO, Submitted.
        var response = await Approve(6, MarkId, comment: null);

        await AssertProblemDetails(response, HttpStatusCode.Forbidden);
        await AssertUnchanged(6, "Submitted", historyCount: 0);
    }

    [Fact]
    public async Task Approve_FinanceOwnPo_Returns403()
    {
        // PO-1007: Fiona's own PO, ManagerApproved, 1 history entry.
        var response = await Approve(7, FionaId, comment: null);

        await AssertProblemDetails(response, HttpStatusCode.Forbidden);
        await AssertUnchanged(7, "ManagerApproved", historyCount: 1);
    }

    [Fact]
    public async Task Approve_WrongStatus_Returns409()
    {
        // Fiona (Finance) on PO-1001, which is Submitted (Manager's step).
        var response = await Approve(1, FionaId, comment: null);

        await AssertProblemDetails(response, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Approve_UnknownId_Returns404()
    {
        var response = await Approve(999, MarkId, comment: null);

        var problem = await AssertProblemDetails(response, HttpStatusCode.NotFound);
        // A 404 from a missing route has no detail naming the PO, so this can't pass by accident.
        Assert.True(problem.TryGetProperty("detail", out var detail), "ProblemDetails has no detail.");
        Assert.Contains("999", detail.GetString());
    }

    [Fact]
    public async Task Approve_UnknownUser_Returns401()
    {
        var response = await Approve(1, UnknownUserId, comment: null);

        await AssertProblemDetails(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Approve_UnknownUserWithInvalidBody_Returns401()
    {
        // Rule 14: 401 is checked before 400, so a malformed body must not win.
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/purchase-orders/1/approve")
        {
            Content = new StringContent("{ \"comment\": ", Encoding.UTF8, "application/json")
        };
        request.Headers.Add(UserHeader, UnknownUserId);

        var response = await _client.SendAsync(request);

        await AssertProblemDetails(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Approve_ManagerMalformedBody_Returns400()
    {
        // Rule 14: a malformed body is 400, checked right after 401 and before 404/403/409.
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/purchase-orders/1/approve")
        {
            Content = new StringContent("{ \"comment\": ", Encoding.UTF8, "application/json")
        };
        request.Headers.Add(UserHeader, MarkId);

        var response = await _client.SendAsync(request);

        await AssertProblemDetails(response, HttpStatusCode.BadRequest);
        await AssertUnchanged(1, "Submitted", historyCount: 0);
    }

    [Fact]
    public async Task Approve_CommentOver500Chars_Returns400()
    {
        var response = await Approve(1, MarkId, new string('x', 501));

        await AssertProblemDetails(response, HttpStatusCode.BadRequest);
        await AssertUnchanged(1, "Submitted", historyCount: 0);
    }

    [Fact]
    public async Task Approve_BlankComment_Returns200AndStoresNullComment()
    {
        var response = await Approve(1, MarkId, "   ");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var po = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Approved", po.GetProperty("status").GetString());

        var saved = await GetPo(1);
        var entry = Assert.Single(saved.GetProperty("history").EnumerateArray());
        Assert.Equal(JsonValueKind.Null, entry.GetProperty("comment").ValueKind);
    }

    // ---------- Reject ----------

    [Fact]
    public async Task Reject_WithComment_Returns200RejectedAndSavesHistory()
    {
        var before = DateTime.UtcNow;
        var response = await Reject(1, MarkId, "Over budget");
        var after = DateTime.UtcNow;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var po = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, po.GetProperty("id").GetInt32());
        Assert.Equal("Rejected", po.GetProperty("status").GetString());
        AssertSingleEntry(po, userId: 2, "Mark", "Manager", "Rejected", "Over budget", before, after);

        var saved = await GetPo(1);
        Assert.Equal("Rejected", saved.GetProperty("status").GetString());
        AssertSingleEntry(saved, userId: 2, "Mark", "Manager", "Rejected", "Over budget", before, after);
    }

    [Fact]
    public async Task Reject_MissingComment_Returns400AndNoHistory()
    {
        var response = await Reject(1, MarkId, comment: null);

        await AssertProblemDetails(response, HttpStatusCode.BadRequest);
        await AssertUnchanged(1, "Submitted", historyCount: 0);
    }

    [Fact]
    public async Task Reject_ManagerOwnPo_Returns403()
    {
        var response = await Reject(6, MarkId, "Not needed");

        await AssertProblemDetails(response, HttpStatusCode.Forbidden);
        await AssertUnchanged(6, "Submitted", historyCount: 0);
    }

    [Fact]
    public async Task Reject_FinanceOwnPo_Returns403()
    {
        var response = await Reject(7, FionaId, "Not needed");

        await AssertProblemDetails(response, HttpStatusCode.Forbidden);
        await AssertUnchanged(7, "ManagerApproved", historyCount: 1);
    }

    [Fact]
    public async Task Reject_RequesterMissingComment_Returns403()
    {
        // Rule 14: 403 beats 400. PO-1006 is Mark's, so Alice fails only on her role.
        var response = await Reject(6, AliceId, comment: null);

        await AssertProblemDetails(response, HttpStatusCode.Forbidden);
        await AssertUnchanged(6, "Submitted", historyCount: 0);
    }

    [Fact]
    public async Task Reject_FinanceSubmitted_Returns409()
    {
        var response = await Reject(1, FionaId, "Over budget");

        await AssertProblemDetails(response, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Reject_UnknownId_Returns404()
    {
        var response = await Reject(999, MarkId, "Over budget");

        var problem = await AssertProblemDetails(response, HttpStatusCode.NotFound);
        // A 404 from a missing route has no detail naming the PO, so this can't pass by accident.
        Assert.True(problem.TryGetProperty("detail", out var detail), "ProblemDetails has no detail.");
        Assert.Contains("999", detail.GetString());
    }

    [Theory]
    [InlineData(MarkId, 4)]   // PO-1004 Approved
    [InlineData(MarkId, 5)]   // PO-1005 Rejected
    [InlineData(FionaId, 4)]
    [InlineData(FionaId, 5)]
    public async Task Reject_FinalStatus_Returns409(string userId, int poId)
    {
        var response = await Reject(poId, userId, "Too late");

        await AssertProblemDetails(response, HttpStatusCode.Conflict);
    }

    // ---------- Helpers ----------

    private Task<HttpResponseMessage> Approve(int poId, string userId, string? comment) =>
        Post($"/api/purchase-orders/{poId}/approve", userId, comment);

    private Task<HttpResponseMessage> Reject(int poId, string userId, string? comment) =>
        Post($"/api/purchase-orders/{poId}/reject", userId, comment);

    private Task<HttpResponseMessage> Post(string url, string userId, string? comment)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(new { comment })
        };
        request.Headers.Add(UserHeader, userId);
        return _client.SendAsync(request);
    }

    private async Task<JsonElement> GetPo(int poId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/purchase-orders/{poId}");
        request.Headers.Add(UserHeader, AliceId);
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    // Rule 13: a failed approve or reject changes nothing.
    private async Task AssertUnchanged(int poId, string expectedStatus, int historyCount)
    {
        var po = await GetPo(poId);
        Assert.Equal(expectedStatus, po.GetProperty("status").GetString());
        Assert.Equal(historyCount, po.GetProperty("history").GetArrayLength());
    }

    private static void AssertSingleEntry(
        JsonElement po, int userId, string userName, string role, string decision, string? comment,
        DateTime notBefore, DateTime notAfter)
    {
        var entry = Assert.Single(po.GetProperty("history").EnumerateArray());
        Assert.Equal(userId, entry.GetProperty("userId").GetInt32());
        Assert.Equal(userName, entry.GetProperty("userName").GetString());
        Assert.Equal(role, entry.GetProperty("role").GetString());
        Assert.Equal(decision, entry.GetProperty("decision").GetString());
        Assert.Equal(comment, entry.GetProperty("comment").GetString());

        // Date is UTC: read it as UTC and check it falls within the request window (1 s margin).
        var decidedAt = DateTime.Parse(
            entry.GetProperty("decidedAt").GetString()!,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        Assert.InRange(decidedAt, notBefore.AddSeconds(-1), notAfter.AddSeconds(1));
    }

    // Same checks as the Task 2 tests: status code, problem+json content type and status in the body.
    private static async Task<JsonElement> AssertProblemDetails(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
        return problem;
    }
}
