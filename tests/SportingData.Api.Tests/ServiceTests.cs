using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SportingData.Api.Controllers;
using SportingData.Api.Security;
using SportingData.Application.Abstractions;
using SportingData.Application.Common;
using SportingData.Application.Models;
using SportingData.Application.Services;
using SportingData.Domain.Entities;
using SportingData.Domain.Enums;
using SportingData.Infrastructure.Persistence;
using SportingData.Infrastructure.Services;
using Xunit;

namespace SportingData.Api.Tests;

public sealed class ServiceTests
{
    [Fact]
    public async Task RegisterAsync_ShouldHashPasswordAndReturnToken()
    {
        await using var context = CreateContext();
        var service = CreateAuthService(context);

        var response = await service.RegisterAsync(new RegisterRequest
        {
            FullName = "Ana Analyst",
            Email = "ana@sportingdata.local",
            Password = "SportingData123!",
            Role = UserRole.Analyst
        });

        var storedUser = await context.Users.SingleAsync();
        Assert.Equal("ana@sportingdata.local", response.Email);
        Assert.NotEqual("SportingData123!", storedUser.PasswordHash);
        Assert.False(string.IsNullOrWhiteSpace(response.Token));
    }

    [Fact]
    public async Task LoginAsync_ShouldRejectInvalidPassword()
    {
        await using var context = CreateContext();
        var service = CreateAuthService(context);

        await service.RegisterAsync(new RegisterRequest
        {
            FullName = "Coach Test",
            Email = "coach@sportingdata.local",
            Password = "CorrectPass1!",
            Role = UserRole.Coach
        });

        await Assert.ThrowsAsync<ForbiddenException>(() => service.LoginAsync(new LoginRequest
        {
            Email = "coach@sportingdata.local",
            Password = "WrongPass1!"
        }));
    }

    [Fact]
    public async Task CreateTeam_ShouldPersistTeam()
    {
        await using var context = CreateContext();
        var service = new TeamService(new TeamRepository(context), context);

        var created = await service.CreateAsync(new TeamRequest
        {
            Name = "Lions FC",
            ShortCode = "LIO",
            Country = "Brazil",
            CoachName = "Marcos Silva"
        });

        Assert.Equal("Lions FC", created.Name);
        Assert.Single(context.Teams);
    }

    [Fact]
    public async Task CreateMatch_ShouldRejectDuplicateMatch()
    {
        await using var context = CreateContext();
        var teamRepository = new TeamRepository(context);
        var matchRepository = new MatchRepository(context);
        var teamService = new TeamService(teamRepository, context);
        var matchService = new MatchService(matchRepository, teamRepository, context);

        var homeTeam = await teamService.CreateAsync(new TeamRequest
        {
            Name = "Lions FC",
            ShortCode = "LIO",
            Country = "Brazil",
            CoachName = "Marcos Silva"
        });
        var awayTeam = await teamService.CreateAsync(new TeamRequest
        {
            Name = "Wolves United",
            ShortCode = "WOL",
            Country = "Brazil",
            CoachName = "Ana Costa"
        });

        var request = new MatchRequest
        {
            HomeTeamId = homeTeam.Id,
            AwayTeamId = awayTeam.Id,
            MatchDateUtc = new DateTime(2026, 5, 10, 19, 0, 0, DateTimeKind.Utc),
            Competition = "State League",
            Venue = "Central Arena",
            HomeScore = 2,
            AwayScore = 1
        };

        await matchService.CreateAsync(request);

        await Assert.ThrowsAsync<ConflictException>(() => matchService.CreateAsync(request));
    }

    [Fact]
    public async Task GetMetrics_ShouldFilterByTeam()
    {
        await using var context = CreateContext();
        var teamRepository = new TeamRepository(context);
        var playerRepository = new PlayerRepository(context);
        var matchRepository = new MatchRepository(context);
        var metricRepository = new MetricRepository(context);

        var teamService = new TeamService(teamRepository, context);
        var metricService = new MetricService(metricRepository, playerRepository, teamRepository, matchRepository, context);

        var team = await teamService.CreateAsync(new TeamRequest
        {
            Name = "Lions FC",
            ShortCode = "LIO",
            Country = "Brazil",
            CoachName = "Marcos Silva"
        });
        var otherTeam = await teamService.CreateAsync(new TeamRequest
        {
            Name = "Wolves United",
            ShortCode = "WOL",
            Country = "Brazil",
            CoachName = "Ana Costa"
        });

        await metricService.CreateAsync(new MetricRequest
        {
            Name = "Possession",
            Value = 57,
            Unit = "percent",
            Scope = MetricScope.Team,
            TeamId = team.Id,
            RecordedAtUtc = DateTime.UtcNow
        });
        await metricService.CreateAsync(new MetricRequest
        {
            Name = "Possession",
            Value = 43,
            Unit = "percent",
            Scope = MetricScope.Team,
            TeamId = otherTeam.Id,
            RecordedAtUtc = DateTime.UtcNow
        });

        var filtered = await metricService.GetAllAsync(new MetricFilter { TeamId = team.Id });

        Assert.Single(filtered);
        Assert.All(filtered, metric => Assert.Equal(team.Id, metric.TeamId));
    }

    [Fact]
    public async Task ImportAsync_ShouldRejectEmptyExternalPayload()
    {
        await using var context = CreateContext();
        var service = new ImportService(
            new FakeExternalSportsDataService(new ExternalImportPayload()),
            new TeamRepository(context),
            new PlayerRepository(context),
            new MatchRepository(context),
            new MetricRepository(context),
            context);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.ImportAsync(false));

        Assert.Contains("returned no data", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ImportAsync_ShouldUpsertRepeatedTeamMetrics()
    {
        await using var context = CreateContext();
        var payload = new ExternalImportPayload
        {
            Teams =
            [
                new TeamSeed
                {
                    Name = "Lions FC",
                    ShortCode = "LIO",
                    Country = "Brazil",
                    CoachName = "Marcos Silva"
                }
            ],
            Metrics =
            [
                new MetricSeed
                {
                    Name = "LeaguePoints",
                    Value = 57,
                    Unit = "points",
                    Scope = MetricScope.Team,
                    TeamShortCode = "LIO",
                    RecordedAtUtc = new DateTime(2026, 5, 26, 0, 0, 0, DateTimeKind.Utc)
                }
            ]
        };

        var service = new ImportService(
            new FakeExternalSportsDataService(payload),
            new TeamRepository(context),
            new PlayerRepository(context),
            new MatchRepository(context),
            new MetricRepository(context),
            context);

        await service.ImportAsync(false);

        payload.Metrics[0].Value = 60;
        await service.ImportAsync(false);

        var metrics = await context.Metrics.ToListAsync();

        Assert.Single(metrics);
        Assert.Equal(60, metrics[0].Value);
    }

    [Fact]
    public async Task ImportAsync_ShouldPersistTeamCrestUrl()
    {
        await using var context = CreateContext();
        var payload = new ExternalImportPayload
        {
            Teams =
            [
                new TeamSeed
                {
                    Name = "Lions FC",
                    ShortCode = "LIO",
                    Country = "Brazil",
                    CoachName = "Marcos Silva",
                    CrestUrl = "https://crests.example/lio.png"
                }
            ]
        };

        var service = new ImportService(
            new FakeExternalSportsDataService(payload),
            new TeamRepository(context),
            new PlayerRepository(context),
            new MatchRepository(context),
            new MetricRepository(context),
            context);

        await service.ImportAsync(false);

        var team = await context.Teams.SingleAsync();

        Assert.Equal("https://crests.example/lio.png", team.CrestUrl);
    }

    [Fact]
    public async Task ImportAsync_ShouldArchiveExistingDuplicateTeamMetrics()
    {
        await using var context = CreateContext();
        var team = new Team
        {
            Name = "Lions FC",
            ShortCode = "LIO",
            Country = "Brazil",
            CoachName = "Marcos Silva"
        };

        await context.Teams.AddAsync(team);
        await context.Metrics.AddRangeAsync(
            new Metric
            {
                Name = "LeaguePoints",
                Value = 55,
                Unit = "points",
                Scope = MetricScope.Team,
                Team = team,
                RecordedAtUtc = new DateTime(2026, 5, 20, 0, 0, 0, DateTimeKind.Utc)
            },
            new Metric
            {
                Name = "LeaguePoints",
                Value = 56,
                Unit = "points",
                Scope = MetricScope.Team,
                Team = team,
                RecordedAtUtc = new DateTime(2026, 5, 21, 0, 0, 0, DateTimeKind.Utc)
            });
        await context.SaveChangesAsync();

        var payload = new ExternalImportPayload
        {
            Metrics =
            [
                new MetricSeed
                {
                    Name = "LeaguePoints",
                    Value = 60,
                    Unit = "points",
                    Scope = MetricScope.Team,
                    TeamShortCode = "LIO",
                    RecordedAtUtc = new DateTime(2026, 5, 26, 0, 0, 0, DateTimeKind.Utc)
                }
            ]
        };

        var service = new ImportService(
            new FakeExternalSportsDataService(payload),
            new TeamRepository(context),
            new PlayerRepository(context),
            new MatchRepository(context),
            new MetricRepository(context),
            context);

        await service.ImportAsync(false);

        var activeMetrics = await context.Metrics.Where(metric => !metric.IsArchived).ToListAsync();
        var archivedMetrics = await context.Metrics.Where(metric => metric.IsArchived).ToListAsync();

        Assert.Single(activeMetrics);
        Assert.Single(archivedMetrics);
        Assert.Equal(60, activeMetrics[0].Value);
    }

    [Theory]
    [InlineData(typeof(TeamsController), nameof(TeamsController.Create))]
    [InlineData(typeof(TeamsController), nameof(TeamsController.Update))]
    [InlineData(typeof(TeamsController), nameof(TeamsController.Delete))]
    [InlineData(typeof(PlayersController), nameof(PlayersController.Create))]
    [InlineData(typeof(PlayersController), nameof(PlayersController.Update))]
    [InlineData(typeof(PlayersController), nameof(PlayersController.Delete))]
    [InlineData(typeof(MatchesController), nameof(MatchesController.Create))]
    [InlineData(typeof(MatchesController), nameof(MatchesController.Update))]
    [InlineData(typeof(MatchesController), nameof(MatchesController.Delete))]
    [InlineData(typeof(MetricsController), nameof(MetricsController.Create))]
    [InlineData(typeof(MetricsController), nameof(MetricsController.Update))]
    [InlineData(typeof(MetricsController), nameof(MetricsController.Delete))]
    public void MutatingEndpoints_ShouldRequireAdministratorPolicy(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);

        Assert.NotNull(method);

        var authorizeAttribute = method!.GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorizeAttribute);
        Assert.Equal(AppPolicies.AdministratorOnly, authorizeAttribute!.Policy);
    }

    [Fact]
    public void ImportsController_ShouldRequireAdministratorPolicy()
    {
        var authorizeAttribute = typeof(ImportsController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorizeAttribute);
        Assert.Equal(AppPolicies.AdministratorOnly, authorizeAttribute!.Policy);
    }

    private static SportingDataDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<SportingDataDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new SportingDataDbContext(options);
    }

    private static AuthService CreateAuthService(SportingDataDbContext context)
    {
        return new AuthService(
            new UserRepository(context),
            new PasswordService(),
            new FakeJwtTokenService(),
            context);
    }

    private sealed class FakeJwtTokenService : IJwtTokenService
    {
        public string GenerateToken(User user) => $"token-for-{user.Email}";
    }

    private sealed class FakeExternalSportsDataService(ExternalImportPayload payload) : IExternalSportsDataService
    {
        public Task<ExternalImportPayload> FetchAsync(bool useSampleData, CancellationToken cancellationToken = default)
            => Task.FromResult(payload);
    }
}
