using LinkShortener.Application.Links;

namespace LinkShortener.UnitTests.Links;

public sealed class CreateLinkTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateAsync_creates_generated_code_with_zero_accesses()
    {
        var repository = new FakeLinkRepository();
        var service = CreateService(repository, new FakeLinkCodeGenerator("AB23456"));

        var outcome = await service.CreateAsync(
            new CreateLinkCommand("https://example.com/page", null, null),
            CancellationToken.None);

        Assert.True(outcome.Succeeded);
        Assert.Equal("AB23456", outcome.Link!.Code);
        Assert.Equal(0, outcome.Link.AccessCount);
    }

    [Fact]
    public async Task CreateAsync_preserves_custom_code_and_normalizes_lookup_value()
    {
        var service = CreateService(new FakeLinkRepository(), new FakeLinkCodeGenerator());

        var outcome = await service.CreateAsync(
            new CreateLinkCommand("https://example.com", "AbC2", null),
            CancellationToken.None);

        Assert.True(outcome.Succeeded);
        Assert.Equal("AbC2", outcome.Link!.Code);
        Assert.Equal("ABC2", outcome.Link.NormalizedCode);
    }

    [Fact]
    public async Task CreateAsync_accepts_2048_character_url_and_rejects_2049()
    {
        var prefix = "https://example.com/";
        var validUrl = prefix + new string('a', 2048 - prefix.Length);
        var invalidUrl = validUrl + "a";
        var service = CreateService(
            new FakeLinkRepository(),
            new FakeLinkCodeGenerator("AAAAAAA"));

        var validOutcome = await service.CreateAsync(
            new CreateLinkCommand(validUrl, null, null),
            CancellationToken.None);
        var invalidOutcome = await service.CreateAsync(
            new CreateLinkCommand(invalidUrl, null, null),
            CancellationToken.None);

        Assert.True(validOutcome.Succeeded);
        Assert.Equal(CreateLinkError.InvalidDestinationUrl, invalidOutcome.Error);
    }

    [Theory]
    [InlineData("ftp://example.com")]
    [InlineData("not a URL")]
    [InlineData("https://")]
    public async Task CreateAsync_rejects_non_http_or_invalid_urls(string destinationUrl)
    {
        var service = CreateService(new FakeLinkRepository(), new FakeLinkCodeGenerator());

        var outcome = await service.CreateAsync(
            new CreateLinkCommand(destinationUrl, null, null),
            CancellationToken.None);

        Assert.Equal(CreateLinkError.InvalidDestinationUrl, outcome.Error);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("ABC0")]
    [InlineData("ABCI")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTU")]
    public async Task CreateAsync_rejects_invalid_custom_codes(string code)
    {
        var service = CreateService(new FakeLinkRepository(), new FakeLinkCodeGenerator());

        var outcome = await service.CreateAsync(
            new CreateLinkCommand("https://example.com", code, null),
            CancellationToken.None);

        Assert.Equal(CreateLinkError.InvalidCode, outcome.Error);
    }

    [Fact]
    public async Task CreateAsync_rejects_expiration_at_current_time()
    {
        var service = CreateService(new FakeLinkRepository(), new FakeLinkCodeGenerator());

        var outcome = await service.CreateAsync(
            new CreateLinkCommand("https://example.com", "ABCD", Now),
            CancellationToken.None);

        Assert.Equal(CreateLinkError.InvalidExpiration, outcome.Error);
    }

    [Fact]
    public async Task CreateAsync_rejects_existing_custom_code()
    {
        var repository = new FakeLinkRepository();
        repository.AddExisting(CreateLink("ABCD", "https://existing.example"));
        var service = CreateService(repository, new FakeLinkCodeGenerator());

        var outcome = await service.CreateAsync(
            new CreateLinkCommand("https://example.com", "abcd", null),
            CancellationToken.None);

        Assert.Equal(CreateLinkError.CodeAlreadyExists, outcome.Error);
    }

    [Fact]
    public async Task CreateAsync_retries_generated_code_already_in_use()
    {
        var repository = new FakeLinkRepository();
        repository.AddExisting(CreateLink("AAAAAAA", "https://existing.example"));
        var generator = new FakeLinkCodeGenerator("AAAAAAA", "BBBBBBB");
        var service = CreateService(repository, generator);

        var outcome = await service.CreateAsync(
            new CreateLinkCommand("https://example.com", null, null),
            CancellationToken.None);

        Assert.True(outcome.Succeeded);
        Assert.Equal("BBBBBBB", outcome.Link!.Code);
        Assert.Equal(2, generator.Calls);
    }

    [Fact]
    public async Task CreateAsync_retries_generated_code_conflict_from_database()
    {
        var repository = new FakeLinkRepository();
        repository.QueueAddResult(false, true);
        var generator = new FakeLinkCodeGenerator("AAAAAAA", "BBBBBBB");
        var service = CreateService(repository, generator);

        var outcome = await service.CreateAsync(
            new CreateLinkCommand("https://example.com", null, null),
            CancellationToken.None);

        Assert.True(outcome.Succeeded);
        Assert.Equal("BBBBBBB", outcome.Link!.Code);
        Assert.Equal(2, generator.Calls);
    }

    [Fact]
    public async Task CreateAsync_returns_explicit_error_when_generated_code_retries_are_exhausted()
    {
        var repository = new FakeLinkRepository();
        repository.AddExisting(CreateLink("AAAAAAA", "https://existing.example"));
        var generator = new FakeLinkCodeGenerator(
            "AAAAAAA",
            "AAAAAAA",
            "AAAAAAA",
            "AAAAAAA",
            "AAAAAAA");
        var service = CreateService(repository, generator);

        var outcome = await service.CreateAsync(
            new CreateLinkCommand("https://example.com", null, null),
            CancellationToken.None);

        Assert.Equal(CreateLinkError.CodeGenerationFailed, outcome.Error);
        Assert.Equal(5, generator.Calls);
    }

    private static LinkService CreateService(
        FakeLinkRepository repository,
        ILinkCodeGenerator generator)
    {
        return new LinkService(repository, generator, new FixedTimeProvider(Now));
    }

    private static ShortLink CreateLink(string code, string destinationUrl)
    {
        return new ShortLink(
            code,
            code.ToUpperInvariant(),
            destinationUrl,
            null);
    }
}
