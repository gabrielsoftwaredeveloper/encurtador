namespace LinkShortener.Application.Links;

public interface ILinkRepository
{
    Task<ShortLink?> FindByNormalizedCodeAsync(
        string normalizedCode,
        CancellationToken cancellationToken);

    Task<bool> IsCodeAvailableAsync(
        string normalizedCode,
        CancellationToken cancellationToken);

    Task<bool> TryAddAsync(
        ShortLink link,
        CancellationToken cancellationToken);

    Task<int> IncrementAccessCountIfActiveAsync(
        string normalizedCode,
        DateTime nowUtc,
        CancellationToken cancellationToken);
}
