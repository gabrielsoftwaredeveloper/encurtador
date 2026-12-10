using System.Net;
using LinkShortener.Application.Links;
using LinkShortener.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LinkShortener.IntegrationTests.Links;

public sealed class RedirectLinkEndpointTests : IDisposable
{
    private readonly LinkShortenerApiFactory _factory = new();
    private readonly HttpClient _client;

    public RedirectLinkEndpointTests()
    {
        _client = _factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
    }

    [Fact]
    public async Task Get_redirects_and_increments_exactly_once()
    {
        await SeedLinkAsync(CreateLink("ABCD", "https://example.com/destination", null));

        using var response = await _client.GetAsync("/ABCD");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(
            "https://example.com/destination",
            response.Headers.Location?.ToString());
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.Equal(1, await ReadAccessCountAsync("ABCD"));
    }

    [Fact]
    public async Task Get_returns_404_for_unknown_code()
    {
        using var response = await _client.GetAsync("/MISS");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Get_returns_410_and_does_not_count_expired_access()
    {
        await SeedLinkAsync(
            CreateLink(
                "EXPR",
                "https://example.com/expired",
                DateTime.UtcNow.AddMinutes(-1)));
        await SetAccessCountAsync("EXPR", 4);

        using var response = await _client.GetAsync("/EXPR");

        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Equal(4L, await ReadAccessCountAsync("EXPR"));
    }

    [Fact]
    public async Task Get_counts_100_concurrent_successful_accesses_without_lost_increments()
    {
        await SeedLinkAsync(CreateLink("MANY", "https://example.com", null));

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 100).Select(_ => _client.GetAsync("/MANY")));

        try
        {
            Assert.All(responses, response =>
                Assert.Equal(HttpStatusCode.Redirect, response.StatusCode));
            Assert.Equal(100L, await ReadAccessCountAsync("MANY"));
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
    }

    [Fact]
    public async Task Link_and_count_survive_api_restart()
    {
        var databasePath = _factory.DatabasePath;
        await SeedLinkAsync(CreateLink("PERS", "https://example.com/persist", null));
        using (var firstResponse = await _client.GetAsync("/PERS"))
        {
            Assert.Equal(HttpStatusCode.Redirect, firstResponse.StatusCode);
        }

        _client.Dispose();
        _factory.Dispose();

        using var restartedFactory = new LinkShortenerApiFactory(databasePath);
        using var restartedClient = restartedFactory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
        using var response = await restartedClient.GetAsync("/PERS");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(
            "https://example.com/persist",
            response.Headers.Location?.ToString());
        Assert.Equal(2L, await ReadAccessCountAsync(restartedFactory, "PERS"));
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

    private Task<long> ReadAccessCountAsync(string code)
    {
        return ReadAccessCountAsync(_factory, code);
    }

    private static async Task<long> ReadAccessCountAsync(
        LinkShortenerApiFactory factory,
        string code)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LinksDbContext>();
        return await dbContext.ShortLinks
            .Where(link => link.NormalizedCode == code.ToUpperInvariant())
            .Select(link => link.AccessCount)
            .SingleAsync();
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
