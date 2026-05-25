using Microsoft.EntityFrameworkCore;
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
}
