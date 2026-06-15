using Microsoft.Extensions.DependencyInjection;
using SportingData.Application.Abstractions;
using SportingData.Application.Services;

namespace SportingData.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<IPlayerService, PlayerService>();
        services.AddScoped<IMatchService, MatchService>();
        services.AddScoped<IMetricService, MetricService>();
        services.AddScoped<IImportService, ImportService>();
        services.AddScoped<IMetricSyncService, MetricSyncService>();

        return services;
    }
}
