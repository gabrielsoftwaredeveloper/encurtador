using LinkShortener.Api.Contracts.Links;
using LinkShortener.Application.Links;

namespace LinkShortener.Api.Endpoints;

public static class LinksEndpoints
{
    public static IEndpointRouteBuilder MapLinksEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(
            "/api/links",
            async (
                CreateLinkRequest request,
                LinkService linkService,
                IConfiguration configuration,
                CancellationToken cancellationToken) =>
            {
                var outcome = await linkService.CreateAsync(
                    new CreateLinkCommand(
                        request.DestinationUrl,
                        request.Code,
                        request.ExpiresAtUtc),
                    cancellationToken);

                if (outcome.Link is { } link)
                {
                    var publicBaseUrl = configuration["Links:PublicBaseUrl"];
                    if (!Uri.TryCreate(
                            publicBaseUrl,
                            UriKind.Absolute,
                            out var baseUri)
                        || (baseUri.Scheme != Uri.UriSchemeHttp
                            && baseUri.Scheme != Uri.UriSchemeHttps))
                    {
                        throw new InvalidOperationException(
                            "A configuração Links:PublicBaseUrl deve ser uma URL HTTP ou HTTPS absoluta.");
                    }

                    var shortUrl = new Uri(
                        $"{baseUri.AbsoluteUri.TrimEnd('/')}/{link.Code}");
                    return Results.Created(
                        shortUrl,
                        new CreateLinkResponse(
                            link.Code,
                            shortUrl.AbsoluteUri,
                            link.ExpiresAtUtc));
                }

                return ToProblem(outcome.Error);
            });

        endpoints.MapGet(
            "/{code}",
            async (
                string code,
                LinkService linkService,
                HttpContext httpContext,
                CancellationToken cancellationToken) =>
            {
                var outcome = await linkService.RedirectAsync(
                    code,
                    cancellationToken);

                if (outcome.Status == RedirectLinkStatus.Redirect
                    && outcome.DestinationUrl is { } destinationUrl)
                {
                    httpContext.Response.Headers.CacheControl = "no-store";
                    return Results.Redirect(destinationUrl);
                }

                return outcome.Status switch
                {
                    RedirectLinkStatus.NotFound =>
                        Results.Problem(
                            statusCode: StatusCodes.Status404NotFound,
                            title: "Link não encontrado",
                            detail: "Não existe um link com o código informado."),
                    RedirectLinkStatus.Expired =>
                        Results.Problem(
                            statusCode: StatusCodes.Status410Gone,
                            title: "Link expirado",
                            detail: "O link expirou e não pode mais redirecionar."),
                    _ => throw new InvalidOperationException(
                        $"Resultado de redirecionamento não tratado: {outcome.Status}.")
                };
            });

        endpoints.MapGet(
            "/api/links/{code}/stats",
            async (
                string code,
                LinkService linkService,
                CancellationToken cancellationToken) =>
            {
                var outcome = await linkService.GetStatsAsync(
                    code,
                    cancellationToken);

                if (!outcome.Found)
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Link não encontrado",
                        detail: "Não existe um link com o código informado.");
                }

                if (outcome.Code is null)
                {
                    throw new InvalidOperationException(
                        "A consulta encontrou um link sem código.");
                }

                return Results.Ok(
                    new LinkStatsResponse(outcome.Code, outcome.AccessCount));
            });

        return endpoints;
    }

    private static IResult ToProblem(CreateLinkError? error)
    {
        var (statusCode, title, detail) = error switch
        {
            CreateLinkError.InvalidDestinationUrl =>
                (StatusCodes.Status400BadRequest, "URL inválida",
                    "A URL de destino deve ser absoluta, usar HTTP ou HTTPS e ter no máximo 2048 caracteres."),
            CreateLinkError.InvalidCode =>
                (StatusCodes.Status400BadRequest, "Código inválido",
                    "O código deve conter de 4 a 20 caracteres do alfabeto permitido."),
            CreateLinkError.InvalidExpiration =>
                (StatusCodes.Status400BadRequest, "Expiração inválida",
                    "A data de expiração deve estar no futuro."),
            CreateLinkError.CodeAlreadyExists =>
                (StatusCodes.Status400BadRequest, "Código indisponível",
                    "O código informado já está em uso."),
            CreateLinkError.CodeGenerationFailed =>
                (StatusCodes.Status503ServiceUnavailable, "Serviço temporariamente indisponível",
                    "Não foi possível gerar um código único. Tente novamente."),
            _ => throw new InvalidOperationException(
                $"Resultado de criação não tratado: {error}.")
        };

        return Results.Problem(
            statusCode: statusCode,
            title: title,
            detail: detail);
    }
}
