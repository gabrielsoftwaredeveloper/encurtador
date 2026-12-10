using LinkShortener.Application.Links;

namespace LinkShortener.UnitTests.Links;

public sealed class GetLinkStatsTests
{
    [Fact]
    public async Task GetStatsAsync_returns_stored_count_without_incrementing()
    {
        var repository = new FakeLinkRepository();
        repository.AddExisting(CreateLink("AbC2", "https://example.com", null));
        var service = CreateService(repository);

        var outcome = await service.GetStatsAsync("abc2", CancellationToken.None);

        Assert.True(outcome.Found);
        Assert.Equal("AbC2", outcome.Code);
        Assert.Equal(0, outcome.AccessCount);
        Assert.Equal(0, repository.IncrementCalls);
    }

    [Fact]
    public async Task GetStatsAsync_returns_count_for_expired_link()
    {
        var repository = new FakeLinkRepository();
        repository.AddExisting(
            CreateLink("ABCD", "https://example.com", DateTime.UtcNow.AddDays(-1)));
        var service = CreateService(repository);

        var outcome = await service.GetStatsAsync("ABCD", CancellationToken.None);

        Assert.True(outcome.Found);
        Assert.Equal(0, outcome.AccessCount);
        Assert.Equal(0, repository.IncrementCalls);
    }

    [Fact]
    public async Task GetStatsAsync_returns_not_found_for_unknown_code()
    {
        var repository = new FakeLinkRepository();
        var service = CreateService(repository);

        var outcome = await service.GetStatsAsync("MISS", CancellationToken.None);

        Assert.False(outcome.Found);
        Assert.Equal(0, repository.IncrementCalls);
    }

    private static LinkService CreateService(FakeLinkRepository repository)
    {
        return new LinkService(
            repository,
            new FakeLinkCodeGenerator(),
            TimeProvider.System);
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
}
