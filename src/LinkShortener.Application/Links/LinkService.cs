namespace LinkShortener.Application.Links;

public sealed class LinkService
{
    private const string AllowedAlphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";
    private const int MaxGeneratedCodeAttempts = 5;

    public LinkService(
        ILinkRepository repository,
        ILinkCodeGenerator codeGenerator,
        TimeProvider timeProvider)
    {
        Repository = repository;
        CodeGenerator = codeGenerator;
        TimeProvider = timeProvider;
    }

    private ILinkRepository Repository { get; }

    private ILinkCodeGenerator CodeGenerator { get; }

    private TimeProvider TimeProvider { get; }

    public async Task<CreateLinkOutcome> CreateAsync(
        CreateLinkCommand command,
        CancellationToken cancellationToken)
    {
        if (!IsValidDestinationUrl(command.DestinationUrl))
        {
            return new CreateLinkOutcome(null, CreateLinkError.InvalidDestinationUrl);
        }

        if (command.CustomCode is not null && !IsValidCode(command.CustomCode))
        {
            return new CreateLinkOutcome(null, CreateLinkError.InvalidCode);
        }

        var now = TimeProvider.GetUtcNow();
        if (command.ExpiresAtUtc is { } expiration && expiration <= now)
        {
            return new CreateLinkOutcome(null, CreateLinkError.InvalidExpiration);
        }

        var expiresAtUtc = command.ExpiresAtUtc?.UtcDateTime;
        var attempts = command.CustomCode is null ? MaxGeneratedCodeAttempts : 1;

        for (var attempt = 0; attempt < attempts; attempt++)
        {
            var code = command.CustomCode ?? CodeGenerator.Generate();
            var normalizedCode = code.ToUpperInvariant();

            if (!await Repository.IsCodeAvailableAsync(normalizedCode, cancellationToken))
            {
                if (command.CustomCode is not null)
                {
                    return new CreateLinkOutcome(null, CreateLinkError.CodeAlreadyExists);
                }

                continue;
            }

            var link = new ShortLink(
                code,
                normalizedCode,
                command.DestinationUrl,
                expiresAtUtc);

            if (await Repository.TryAddAsync(link, cancellationToken))
            {
                return new CreateLinkOutcome(link, null);
            }

            if (command.CustomCode is not null)
            {
                return new CreateLinkOutcome(null, CreateLinkError.CodeAlreadyExists);
            }
        }

        return new CreateLinkOutcome(null, CreateLinkError.CodeGenerationFailed);
    }

    public async Task<RedirectLinkOutcome> RedirectAsync(
        string code,
        CancellationToken cancellationToken)
    {
        var normalizedCode = code.ToUpperInvariant();
        var link = await Repository.FindByNormalizedCodeAsync(
            normalizedCode,
            cancellationToken);

        if (link is null)
        {
            return new RedirectLinkOutcome(RedirectLinkStatus.NotFound, null);
        }

        var nowUtc = TimeProvider.GetUtcNow().UtcDateTime;
        if (link.ExpiresAtUtc is { } expiresAtUtc && expiresAtUtc <= nowUtc)
        {
            return new RedirectLinkOutcome(RedirectLinkStatus.Expired, null);
        }

        var rowsAffected = await Repository.IncrementAccessCountIfActiveAsync(
            normalizedCode,
            nowUtc,
            cancellationToken);

        return rowsAffected == 1
            ? new RedirectLinkOutcome(
                RedirectLinkStatus.Redirect,
                link.DestinationUrl)
            : new RedirectLinkOutcome(RedirectLinkStatus.Expired, null);
    }

    public async Task<LinkStatsOutcome> GetStatsAsync(
        string code,
        CancellationToken cancellationToken)
    {
        var link = await Repository.FindByNormalizedCodeAsync(
            code.ToUpperInvariant(),
            cancellationToken);

        return link is null
            ? new LinkStatsOutcome(false, null, 0)
            : new LinkStatsOutcome(true, link.Code, link.AccessCount);
    }

    private static bool IsValidDestinationUrl(string value)
    {
        return !string.IsNullOrWhiteSpace(value)
            && value.Length <= 2048
            && Uri.TryCreate(value, UriKind.Absolute, out var destination)
            && (destination.Scheme == Uri.UriSchemeHttp
                || destination.Scheme == Uri.UriSchemeHttps);
    }

    private static bool IsValidCode(string code)
    {
        return code.Length is >= 4 and <= 20
            && code.All(character =>
                AllowedAlphabet.Contains(char.ToUpperInvariant(character)));
    }
}
