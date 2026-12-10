using LinkShortener.Application.Links;

namespace LinkShortener.UnitTests.Links;

public sealed class RedirectLinkTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task RedirectAsync_increments_and_returns_destination_for_active_link()
    {
        var repository = new FakeLinkRepository
        {
            IncrementResult = 1
        };
        repository.AddExisting(CreateLink("ABCD", "https://example.com", null));
        var service = CreateService(repository);

        var outcome = await service.RedirectAsync("abcd", CancellationToken.None);

        Assert.Equal(RedirectLinkStatus.Redirect, outcome.Status);
        Assert.Equal("https://example.com", outcome.DestinationUrl);
        Assert.Equal(1, repository.IncrementCalls);
    }

    [Fact]
    public async Task RedirectAsync_does_not_increment_an_expired_link()
    {
        var repository = new FakeLinkRepository();
        repository.AddExisting(
            CreateLink("ABCD", "https://example.com", Now.UtcDateTime.AddTicks(-1)));
        var service = CreateService(repository);

        var outcome = await service.RedirectAsync("ABCD", CancellationToken.None);

        Assert.Equal(RedirectLinkStatus.Expired, outcome.Status);
        Assert.Equal(0, repository.IncrementCalls);
    }

    [Fact]
    public async Task RedirectAsync_returns_not_found_for_unknown_code()
    {
        var repository = new FakeLinkRepository();
        var service = CreateService(repository);

        var outcome = await service.RedirectAsync("ABCD", CancellationToken.None);

        Assert.Equal(RedirectLinkStatus.NotFound, outcome.Status);
        Assert.Equal(0, repository.IncrementCalls);
    }

    [Fact]
    public async Task RedirectAsync_does_not_redirect_when_conditional_increment_affects_no_rows()
    {
        var repository = new FakeLinkRepository
        {
            IncrementResult = 0
        };
        repository.AddExisting(CreateLink("ABCD", "https://example.com", null));
        var service = CreateService(repository);

        var outcome = await service.RedirectAsync("ABCD", CancellationToken.None);

        Assert.Equal(RedirectLinkStatus.Expired, outcome.Status);
        Assert.Equal(1, repository.IncrementCalls);
    }

    private static LinkService CreateService(FakeLinkRepository repository)
    {
        return new LinkService(
            repository,
            new FakeLinkCodeGenerator(),
            new FixedTimeProvider(Now));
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
