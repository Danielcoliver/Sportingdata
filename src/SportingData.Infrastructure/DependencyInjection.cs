using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SportingData.Application.Abstractions;
using SportingData.Infrastructure.Persistence;
using SportingData.Infrastructure.Services;

namespace SportingData.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=sportingdata;Username=postgres;Password=postgres";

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
}
