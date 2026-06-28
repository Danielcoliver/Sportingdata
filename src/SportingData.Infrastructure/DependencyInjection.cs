using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SportingData.Application.Abstractions;
using SportingData.Infrastructure.Persistence;
using SportingData.Infrastructure.Services;

namespace SportingData.Infrastructure;

public static class DependencyInjection
{
    private const string LocalConnectionString =
        "Host=localhost;Port=5432;Database=sportingdata;Username=postgres;Password=postgres";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = ResolveConnectionString(configuration);

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<ExternalProviderOptions>(configuration.GetSection(ExternalProviderOptions.SectionName));
        services.Configure<RapidApiOptions>(configuration.GetSection(RapidApiOptions.SectionName));
        services.PostConfigure<RapidApiOptions>(options =>
        {
            if (string.IsNullOrWhiteSpace(options.ApiKey))
            {
                options.ApiKey = configuration["Rapidapi"] ?? string.Empty;
            }
        });
        services.Configure<DemoAdministratorOptions>(configuration.GetSection(DemoAdministratorOptions.SectionName));

        services.AddDbContext<SportingDataDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<SportingDataDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITeamRepository, TeamRepository>();
        services.AddScoped<IPlayerRepository, PlayerRepository>();
        services.AddScoped<IMatchRepository, MatchRepository>();
        services.AddScoped<IMetricRepository, MetricRepository>();
        services.AddScoped<IPasswordService, PasswordService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<DatabaseSeeder>();

        services.AddHttpClient<IExternalSportsDataService, ExternalSportsDataService>();
        services.AddHttpClient<IPlayerProfileEnrichmentService, SofaScorePlayerEnrichmentService>();
        services.AddHttpClient<IExternalMetricDataService, SofaScoreMetricDataService>();

        return services;
    }

    private static string ResolveConnectionString(IConfiguration configuration)
    {
        var databaseUrl = configuration["DATABASE_URL"];
        if (!string.IsNullOrWhiteSpace(databaseUrl))
        {
            return ConvertPostgresUrl(databaseUrl);
        }

        return configuration.GetConnectionString("DefaultConnection") ?? LocalConnectionString;
    }

    private static string ConvertPostgresUrl(string databaseUrl)
    {
        if (!Uri.TryCreate(databaseUrl, UriKind.Absolute, out var uri) ||
            !uri.Scheme.StartsWith("postgres", StringComparison.OrdinalIgnoreCase))
        {
            return databaseUrl;
        }

        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = userInfo.Length > 0 ? Uri.UnescapeDataString(userInfo[0]) : string.Empty,
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty
        };

        var sslMode = GetQueryParameter(uri.Query, "sslmode");
        if (!string.IsNullOrWhiteSpace(sslMode) &&
            Enum.TryParse<SslMode>(sslMode.Replace("-", string.Empty), ignoreCase: true, out var parsedSslMode))
        {
            builder.SslMode = parsedSslMode;
        }

        return builder.ConnectionString;
    }

    private static string? GetQueryParameter(string query, string key)
    {
        foreach (var part in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = part.Split('=', 2);
            var parameterKey = Uri.UnescapeDataString(pair[0]);
            if (!string.Equals(parameterKey, key, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return pair.Length > 1 ? Uri.UnescapeDataString(pair[1]) : string.Empty;
        }

        return null;
    }
}
