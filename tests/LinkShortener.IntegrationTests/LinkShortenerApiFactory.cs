using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace LinkShortener.IntegrationTests;

public sealed class LinkShortenerApiFactory : WebApplicationFactory<Program>
{
    public LinkShortenerApiFactory(string? databasePath = null)
    {
        DatabasePath = databasePath
            ?? Path.Combine(
                Path.GetTempPath(),
                $"link-shortener-{Guid.NewGuid():N}.db");
    }

    public string DatabasePath { get; }

    public string PublicBaseUrl { get; } = "http://short.test";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting(
            "ConnectionStrings:Links",
            $"Data Source={DatabasePath};Pooling=False");
        builder.UseSetting("Links:PublicBaseUrl", PublicBaseUrl);
        builder.ConfigureAppConfiguration(
            (_, configuration) =>
            {
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["Database:Provider"] = "Sqlite",
                        ["ConnectionStrings:Links"] = $"Data Source={DatabasePath};Pooling=False",
                        ["Links:PublicBaseUrl"] = PublicBaseUrl
                    });
            });
    }
}
