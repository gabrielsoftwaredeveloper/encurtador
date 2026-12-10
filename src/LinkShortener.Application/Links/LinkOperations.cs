namespace LinkShortener.Application.Links;

public sealed record CreateLinkCommand(
    string DestinationUrl,
    string? CustomCode,
    DateTimeOffset? ExpiresAtUtc);

public enum CreateLinkError
{
    InvalidDestinationUrl,
    InvalidCode,
    InvalidExpiration,
    CodeAlreadyExists,
    CodeGenerationFailed
}

public sealed record CreateLinkOutcome(ShortLink? Link, CreateLinkError? Error)
{
    public bool Succeeded => Link is not null;
}

public enum RedirectLinkStatus
{
    Redirect,
    NotFound,
    Expired
}

public sealed record RedirectLinkOutcome(
    RedirectLinkStatus Status,
    string? DestinationUrl);

public sealed record LinkStatsOutcome(bool Found, string? Code, long AccessCount);
