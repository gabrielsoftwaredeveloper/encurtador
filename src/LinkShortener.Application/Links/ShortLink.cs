namespace LinkShortener.Application.Links;

public sealed class ShortLink
{
    private ShortLink()
    {
    }

    public ShortLink(
        string code,
        string normalizedCode,
        string destinationUrl,
        DateTime? expiresAtUtc)
    {
        Id = Guid.NewGuid();
        Code = code;
        NormalizedCode = normalizedCode;
        DestinationUrl = destinationUrl;
        ExpiresAtUtc = expiresAtUtc;
        AccessCount = 0;
    }

    public Guid Id { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public string NormalizedCode { get; private set; } = string.Empty;

    public string DestinationUrl { get; private set; } = string.Empty;

    public DateTime? ExpiresAtUtc { get; private set; }

    public long AccessCount { get; private set; }
}
