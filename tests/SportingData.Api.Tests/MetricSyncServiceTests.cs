using Microsoft.EntityFrameworkCore;
using SportingData.Application.Abstractions;
using SportingData.Application.Models;
using SportingData.Application.Services;
using SportingData.Domain.Entities;
using SportingData.Domain.Enums;
using SportingData.Infrastructure.Persistence;
using Xunit;

namespace SportingData.Api.Tests;

public sealed class MetricSyncServiceTests
{
    [Fact]
    public async Task SyncAsync_ShouldPersistOverallAndMatchMetricsWithoutDuplicating()
    {
        await using var context = CreateContext();
        var homeTeam = new Team
        {
            Name = "Alpha FC",
            ShortCode = "ALP",
            Country = "Brazil",
            CoachName = "Coach"
        };
        var awayTeam = new Team
        {
            Name = "Beta FC",
            ShortCode = "BET",
            Country = "Brazil",
            CoachName = "Coach"
        };
        var player = new Player
        {
            FullName = "Joao Silva",
            Position = "Forward",
            ShirtNumber = 9,
            BirthDate = new DateOnly(2000, 1, 1),
            Team = homeTeam
        };
        var match = new Match
        {
            HomeTeam = homeTeam,
            AwayTeam = awayTeam,
            MatchDateUtc = new DateTime(2026, 5, 20, 19, 0, 0, DateTimeKind.Utc),
            Competition = "League",
            Venue = "Arena",
            HomeScore = 2,
            AwayScore = 1
        };
        await context.AddRangeAsync(homeTeam, awayTeam, player, match);
        await context.SaveChangesAsync();

        var provider = new FakeMetricDataService(homeTeam.Id, match.Id);
        var service = new MetricSyncService(
            provider,
            new TeamRepository(context),
            new PlayerRepository(context),
            new MatchRepository(context),
            new MetricRepository(context),
            context);
        var request = new MetricSyncRequest
        {
            TeamId = homeTeam.Id,
            MaxMatches = 1,
            IncludeOverall = true,
            IncludeMatches = true
        };

        var first = await service.SyncAsync(request);
        var second = await service.SyncAsync(request);

        Assert.Equal(4, first.PlayerOverallMetricsUpserted +
            first.TeamOverallMetricsUpserted +
            first.PlayerMatchMetricsUpserted +
            first.TeamMatchMetricsUpserted);
        Assert.Equal(4, second.PlayerOverallMetricsUpserted +
            second.TeamOverallMetricsUpserted +
            second.PlayerMatchMetricsUpserted +
            second.TeamMatchMetricsUpserted);
        Assert.Equal(4, await context.Metrics.CountAsync());
        Assert.Equal(38, homeTeam.SofaScoreTeamId);
        Assert.Equal(39, awayTeam.SofaScoreTeamId);
        Assert.Equal(9001, match.SofaScoreEventId);
        Assert.Equal(101, player.SofaScorePlayerId);
        Assert.Contains(await context.Metrics.ToListAsync(), metric =>
            metric.Scope == MetricScope.Player &&
            metric.PlayerId == player.Id &&
            metric.MatchId == match.Id);
        Assert.Contains(await context.Metrics.ToListAsync(), metric =>
            metric.Scope == MetricScope.Team &&
            metric.TeamId == homeTeam.Id &&
            metric.MatchId == match.Id);
    }

    private static SportingDataDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<SportingDataDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new SportingDataDbContext(options);
    }

    private sealed class FakeMetricDataService(
        Guid homeTeamId,
        Guid matchId) : IExternalMetricDataService
    {
        public Task<ExternalMetricSyncPayload> FetchAsync(
            ExternalMetricSyncRequest request,
            CancellationToken cancellationToken = default)
        {
            var recordedAt = new DateTime(2026, 5, 20, 19, 0, 0, DateTimeKind.Utc);
            return Task.FromResult(new ExternalMetricSyncPayload
            {
                SofaScoreTeamId = 38,
                Competition = "League",
                Season = "2025/26",
                RequestBudget = 10,
                RequestsMade = 5,
                Matches =
                [
                    new ExternalMetricMatchSeed
                    {
                        MatchId = matchId,
                        SofaScoreEventId = 9001,
                        SofaScoreHomeTeamId = 38,
                        SofaScoreAwayTeamId = 39
                    }
                ],
                Metrics =
                [
                    new ExternalMetricSeed
                    {
                        Name = "Goals",
                        Value = 10,
                        Unit = "goals",
                        Scope = MetricScope.Player,
                        SofaScorePlayerId = 101,
                        PlayerName = "Joao Silva",
                        RecordedAtUtc = recordedAt
                    },
                    new ExternalMetricSeed
                    {
                        Name = "GoalsScored",
                        Value = 50,
                        Unit = "goals",
                        Scope = MetricScope.Team,
                        TeamId = homeTeamId,
                        RecordedAtUtc = recordedAt
                    },
                    new ExternalMetricSeed
                    {
                        Name = "Rating",
                        Value = 8.1m,
                        Unit = "rating",
                        Scope = MetricScope.Player,
                        SofaScorePlayerId = 101,
                        PlayerName = "Joao Silva",
                        MatchId = matchId,
                        RecordedAtUtc = recordedAt
                    },
                    new ExternalMetricSeed
                    {
                        Name = "BallPossession",
                        Value = 55,
                        Unit = "percent",
                        Scope = MetricScope.Team,
                        TeamId = homeTeamId,
                        MatchId = matchId,
                        RecordedAtUtc = recordedAt
                    }
                ]
            });
        }
    }
}
