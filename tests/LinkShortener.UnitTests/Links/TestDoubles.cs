using LinkShortener.Application.Links;

namespace LinkShortener.UnitTests.Links;

internal sealed class FakeLinkRepository : ILinkRepository
{
    private readonly List<ShortLink> _links = [];
    private readonly Queue<bool> _addResults = new();

    public IReadOnlyList<ShortLink> Links => _links;

    public int IncrementCalls { get; private set; }

    public int IncrementResult { get; set; }

    public void AddExisting(ShortLink link)
    {
        _links.Add(link);
    }

    public void QueueAddResult(params bool[] results)
    {
        foreach (var result in results)
        {
            _addResults.Enqueue(result);
        }
    }

    public Task<ShortLink?> FindByNormalizedCodeAsync(
        string normalizedCode,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(
            _links.SingleOrDefault(link => link.NormalizedCode == normalizedCode));
    }

    public Task<bool> IsCodeAvailableAsync(
        string normalizedCode,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(
            _links.All(link => link.NormalizedCode != normalizedCode));
    }

    public Task<bool> TryAddAsync(ShortLink link, CancellationToken cancellationToken)
    {
        if (_addResults.TryDequeue(out var result) && !result)
        {
            return Task.FromResult(false);
        }

        if (_links.Any(existing => existing.NormalizedCode == link.NormalizedCode))
        {
            return Task.FromResult(false);
        }

        _links.Add(link);
        return Task.FromResult(true);
    }

    public Task<int> IncrementAccessCountIfActiveAsync(
        string normalizedCode,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        IncrementCalls++;
        return Task.FromResult(IncrementResult);
    }
}

internal sealed class FakeLinkCodeGenerator(params string[] codes) : ILinkCodeGenerator
{
    private readonly Queue<string> _codes = new(codes);

    public int Calls { get; private set; }

    public string Generate()
    {
        Calls++;
        return _codes.Dequeue();
    }
}

internal sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}
