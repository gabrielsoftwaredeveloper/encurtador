namespace LinkShortener.Api.Contracts.Links;

public sealed record CreateLinkResponse(
    string Code,
    string ShortUrl,
    DateTime? ExpiresAtUtc);
