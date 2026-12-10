using System.Net;
using System.Net.Http.Json;
using LinkShortener.Api.Contracts.Links;
using LinkShortener.Application.Links;
using LinkShortener.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LinkShortener.IntegrationTests.Links;

public sealed class GetLinkStatsEndpointTests : IDisposable
{
    private readonly LinkShortenerApiFactory _factory = new();
    private readonly HttpClient _client;

    public GetLinkStatsEndpointTests()
    {
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task GetStats_is_public_and_returns_exact_count_without_incrementing()
    {
        await SeedLinkAsync(CreateLink("STAT", "https://example.com", null));
        await SetAccessCountAsync("STAT", 7);

        using var response = await _client.GetAsync("/api/links/STAT/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<LinkStatsResponse>();
        Assert.NotNull(result);
        Assert.Equal("STAT", result.Code);
        Assert.Equal(7, result.AccessCount);
        Assert.Equal(7L, await ReadAccessCountAsync("STAT"));
    }

    [Fact]
    public async Task GetStats_returns_accumulated_count_for_expired_link()
    {
        await SeedLinkAsync(
            CreateLink(
                "EXPR",
                "https://example.com",
                DateTime.UtcNow.AddDays(-1)));
        await SetAccessCountAsync("EXPR", 5);

        using var response = await _client.GetAsync("/api/links/EXPR/stats");
        var result = await response.Content.ReadFromJsonAsync<LinkStatsResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(result);
        Assert.Equal(5, result.AccessCount);
    }

    [Fact]
    public async Task GetStats_returns_problem_details_for_unknown_code()
    {
        using var response = await _client.GetAsync("/api/links/MISS/stats");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        DeleteDatabaseFiles(_factory.DatabasePath);
    }

    private async Task SeedLinkAsync(ShortLink link)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LinksDbContext>();
        await dbContext.ShortLinks.AddAsync(link);
        await dbContext.SaveChangesAsync();
    }

    private async Task SetAccessCountAsync(string code, long count)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LinksDbContext>();
        await dbContext.ShortLinks
            .Where(link => link.NormalizedCode == code.ToUpperInvariant())
            .ExecuteUpdateAsync(update =>
                update.SetProperty(link => link.AccessCount, count));
    }

    private async Task<long> ReadAccessCountAsync(string code)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LinksDbContext>();
        return await dbContext.ShortLinks
            .Where(link => link.NormalizedCode == code.ToUpperInvariant())
            .Select(link => link.AccessCount)
            .SingleAsync();
    }

    private static ShortLink CreateLink(
        string code,
        string destinationUrl,
        DateTime? expiresAtUtc)
    {
        return new ShortLink(
            code,
            code.ToUpperInvariant(),
            destinationUrl,
            expiresAtUtc);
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
