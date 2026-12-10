using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LinkShortener.Infrastructure.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddLinkPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var provider = configuration["Database:Provider"];
        var connectionString = configuration.GetConnectionString("Links");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "A configuração ConnectionStrings:Links é obrigatória.");
        }

        if (string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            services.AddDbContext<LinksDbContext>(
                options => options.UseSqlite(connectionString));
        }
        else
        {
            throw new InvalidOperationException(
                $"O provider de banco '{provider ?? "(ausente)"}' não é suportado.");
        }

        services.AddScoped<
            LinkShortener.Application.Links.ILinkRepository,
            LinkRepository>();

        return services;
    }
}
