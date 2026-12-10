using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LinkShortener.Api.Contracts.Links;

namespace LinkShortener.IntegrationTests.Links;

public sealed class CreateLinkEndpointTests : IDisposable
{
    private readonly LinkShortenerApiFactory _factory = new();
    private readonly HttpClient _client;

    public CreateLinkEndpointTests()
    {
        _client = _factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
    }

    [Fact]
    public async Task Post_creates_generated_code_with_allowed_format()
    {
        using var response = await _client.PostAsJsonAsync(
            "/api/links",
            new CreateLinkRequest("https://example.com/page", null, null));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<CreateLinkResponse>();

        Assert.NotNull(result);
        Assert.Equal(7, result.Code.Length);
        Assert.All(result.Code, character =>
            Assert.Contains(
                character,
                "23456789ABCDEFGHJKMNPQRSTUVWXYZ"));
        Assert.Equal(
            $"{_factory.PublicBaseUrl}/{result.Code}",
            result.ShortUrl);
        Assert.Equal(result.ShortUrl, response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Post_accepts_custom_code()
    {
        using var response = await _client.PostAsJsonAsync(
            "/api/links",
            new CreateLinkRequest("https://example.com", "AbC2", null));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<CreateLinkResponse>();

        Assert.Equal("AbC2", result?.Code);
    }

    [Theory]
    [InlineData("ftp://example.com", null, null, "URL")]
    [InlineData("https://example.com", "ABC0", null, "código")]
    [InlineData("https://example.com", "ABCD", "2000-01-01T00:00:00Z", "expiração")]
    public async Task Post_returns_portuguese_problem_details_for_invalid_input(
        string destinationUrl,
        string? code,
        string? expiresAtUtc,
        string expectedTerm)
    {
        using var response = await _client.PostAsJsonAsync(
            "/api/links",
            new
            {
                destinationUrl,
                code,
                expiresAtUtc
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        using var problem = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var detail = problem.RootElement.GetProperty("detail").GetString();
        Assert.NotNull(detail);
        Assert.Contains(expectedTerm, detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Post_allows_exactly_one_concurrent_creation_for_custom_code()
    {
        var request = new CreateLinkRequest(
            "https://example.com",
            "RACE",
            null);

        var responses = await Task.WhenAll(
            _client.PostAsJsonAsync("/api/links", request),
            _client.PostAsJsonAsync("/api/links", request));

        try
        {
            Assert.Single(responses, response =>
                response.StatusCode == HttpStatusCode.Created);
            Assert.Single(responses, response =>
                response.StatusCode == HttpStatusCode.BadRequest);
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        DeleteDatabaseFiles(_factory.DatabasePath);
    }

    private static void DeleteDatabaseFiles(string databasePath)
    {
        foreach (var path in new[] { databasePath, $"{databasePath}-shm", $"{databasePath}-wal" })
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
