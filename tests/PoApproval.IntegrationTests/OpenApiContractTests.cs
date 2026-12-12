using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace PoApproval.IntegrationTests;

// Spec 01, section 4 – the OpenAPI document lists every response in the API table
// for each endpoint, no more and no fewer.
public class OpenApiContractTests : IDisposable
{
    private readonly PoApprovalApiFactory _factory = new();
    private readonly HttpClient _client;

    public OpenApiContractTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    // One row per row of the spec §4 table: Success code + Errors column.
    [Theory]
    [InlineData("get", "/api/purchase-orders", new[] { "200", "401" })]
    [InlineData("get", "/api/purchase-orders/{id}", new[] { "200", "401", "404" })]
    [InlineData("post", "/api/purchase-orders/{id}/approve", new[] { "200", "400", "401", "403", "404", "409" })]
    [InlineData("post", "/api/purchase-orders/{id}/reject", new[] { "200", "400", "401", "403", "404", "409" })]
    public async Task GetOpenApiDocument_Endpoint_ListsExactlySpecResponseCodes(
        string method, string path, string[] expectedCodes)
    {
        var operation = await GetOperation(method, path);

        // Every key under "responses" counts, including "default", so extra codes fail too.
        var actualCodes = operation.GetProperty("responses")
            .EnumerateObject()
            .Select(r => r.Name)
            .Order(StringComparer.Ordinal);

        Assert.Equal(expectedCodes.Order(StringComparer.Ordinal), actualCodes);
    }

    // One row per row of the spec §4 table: Errors column only.
    // "All errors are ProblemDetails", so each error response must declare application/problem+json and nothing else.
    [Theory]
    [InlineData("get", "/api/purchase-orders", new[] { "401" })]
    [InlineData("get", "/api/purchase-orders/{id}", new[] { "401", "404" })]
    [InlineData("post", "/api/purchase-orders/{id}/approve", new[] { "400", "401", "403", "404", "409" })]
    [InlineData("post", "/api/purchase-orders/{id}/reject", new[] { "400", "401", "403", "404", "409" })]
    public async Task GetOpenApiDocument_ErrorResponses_UseProblemJsonContentType(
        string method, string path, string[] errorCodes)
    {
        var operation = await GetOperation(method, path);
        var responses = operation.GetProperty("responses");

        Assert.All(errorCodes, code =>
        {
            Assert.True(responses.TryGetProperty(code, out var errorResponse),
                $"Response {code} is missing for '{method.ToUpperInvariant()} {path}'.");
            Assert.True(errorResponse.TryGetProperty("content", out var content),
                $"Response {code} for '{method.ToUpperInvariant()} {path}' has no content.");

            var contentTypes = content.EnumerateObject().Select(c => c.Name);
            Assert.Equal(["application/problem+json"], contentTypes);
        });
    }

    private async Task<JsonElement> GetOperation(string method, string path)
    {
        var response = await _client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(document.GetProperty("paths").TryGetProperty(path, out var pathItem),
            $"Path '{path}' is missing from the OpenAPI document.");
        Assert.True(pathItem.TryGetProperty(method, out var operation),
            $"Operation '{method.ToUpperInvariant()} {path}' is missing from the OpenAPI document.");

        return operation;
    }
}
