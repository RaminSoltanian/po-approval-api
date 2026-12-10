using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace PoApproval.IntegrationTests;

// Spec 01, Task 2 – Data and GET endpoints.
public class PurchaseOrdersGetTests : IDisposable
{
    private const string UserHeader = "X-User-Id";
    private const string AliceId = "1";
    private const string UnknownUserId = "999";

    private readonly PoApprovalApiFactory _factory = new();
    private readonly HttpClient _client;

    public PurchaseOrdersGetTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task GetList_ValidUser_Returns200WithSevenSeededPos()
    {
        var response = await SendGet("/api/purchase-orders", AliceId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var pos = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, pos.ValueKind);
        Assert.Equal(7, pos.GetArrayLength());

        var items = pos.EnumerateArray().ToList();
        Assert.Equal([1, 2, 3, 4, 5, 6, 7], items.Select(p => p.GetProperty("id").GetInt32()));
        Assert.Equal(
            ["PO-1001", "PO-1002", "PO-1003", "PO-1004", "PO-1005", "PO-1006", "PO-1007"],
            items.Select(p => p.GetProperty("number").GetString()));
        Assert.Equal(
            [1200.00m, 5000.00m, 12500.00m, 800.00m, 3000.00m, 2000.00m, 7500.00m],
            items.Select(p => p.GetProperty("amount").GetDecimal()));
        Assert.Equal(
            ["Submitted", "Submitted", "ManagerApproved", "Approved", "Rejected", "Submitted", "ManagerApproved"],
            items.Select(p => p.GetProperty("status").GetString()));
        Assert.All(items, p => Assert.False(p.TryGetProperty("history", out _)));
    }

    [Fact]
    public async Task GetList_MissingUserHeader_Returns401()
    {
        var response = await SendGet("/api/purchase-orders", userId: null);

        await AssertProblemDetails(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetList_UnknownUser_Returns401()
    {
        var response = await SendGet("/api/purchase-orders", UnknownUserId);

        await AssertProblemDetails(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetList_NonNumericUserHeader_Returns401()
    {
        var response = await SendGet("/api/purchase-orders", "abc");

        await AssertProblemDetails(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetById_ExistingPo_Returns200WithHistory()
    {
        // PO-1005: Rejected by Mark, comment "Not in this quarter's budget".
        var response = await SendGet("/api/purchase-orders/5", AliceId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var po = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(5, po.GetProperty("id").GetInt32());
        Assert.Equal("PO-1005", po.GetProperty("number").GetString());
        Assert.Equal(3000.00m, po.GetProperty("amount").GetDecimal());
        Assert.Equal("Rejected", po.GetProperty("status").GetString());
        Assert.Equal(1, po.GetProperty("requesterId").GetInt32());
        Assert.Equal("Alice", po.GetProperty("requesterName").GetString());

        var history = po.GetProperty("history");
        var entry = Assert.Single(history.EnumerateArray());
        Assert.Equal(2, entry.GetProperty("userId").GetInt32());
        Assert.Equal("Mark", entry.GetProperty("userName").GetString());
        Assert.Equal("Manager", entry.GetProperty("role").GetString());
        Assert.Equal("Rejected", entry.GetProperty("decision").GetString());
        Assert.Equal("Not in this quarter's budget", entry.GetProperty("comment").GetString());
    }

    [Fact]
    public async Task GetById_UnknownId_Returns404()
    {
        var response = await SendGet("/api/purchase-orders/999", AliceId);

        await AssertProblemDetails(response, HttpStatusCode.NotFound);
    }

    private Task<HttpResponseMessage> SendGet(string url, string? userId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (userId is not null)
            request.Headers.Add(UserHeader, userId);
        return _client.SendAsync(request);
    }

    // Checks status code, problem+json content type and the status in the body,
    // so an empty 404 from a missing route can't pass by accident.
    private static async Task AssertProblemDetails(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
    }
}
