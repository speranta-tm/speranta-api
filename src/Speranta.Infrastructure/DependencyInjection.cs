using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Speranta.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSperantaPersistence(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Sqlite");

        // Empty, not just missing: appsettings.json ships "" as a placeholder, and an
        // empty string would otherwise open a throwaway in-memory database.
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Sqlite is not configured. See README.md.");
        }

        services.AddDbContext<SperantaDbContext>(options => options
            .UseSqlite(connectionString)
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(new SqliteFunctionsInterceptor()));

        return services;
    }
}
