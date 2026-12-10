namespace LinkShortener.Api.Contracts.Links;

public sealed record CreateLinkRequest(
    string DestinationUrl,
    string? Code,
    DateTimeOffset? ExpiresAtUtc);
