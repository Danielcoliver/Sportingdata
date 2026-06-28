using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SportingData.Application.Models;
using SportingData.Infrastructure.Persistence;
using SportingData.Infrastructure.Services;
using Xunit;

namespace SportingData.Api.Tests;

public sealed class SofaScoreMetricDataServiceTests
{
    [Fact]
    public async Task FetchAsync_ShouldReturnPlayerAndTeamMetricsAndReuseCache()
    {
        await using var dbContext = CreateContext();
        var handler = new MetricHandler();
        using var httpClient = new HttpClient(handler);
        var service = new SofaScoreMetricDataService(
            httpClient,
            Options.Create(new RapidApiOptions
            {
                Enabled = true,
                MetricsEnabled = true,
                ApiKey = "test-key",
                Host = "sofascore.p.rapidapi.com",
                BaseUrl = "https://sofascore.p.rapidapi.com/",
                CacheDurationMinutes = 60,
                CompletedMatchCacheDurationMinutes = 60,
                MinimumRequestIntervalSeconds = 0,
                MaxMetricRequestsPerRun = 10,
                MaxMatchesPerMetricSync = 5
            }),
            dbContext,
            NullLogger<SofaScoreMetricDataService>.Instance);
        var matchDate = new DateTime(2026, 5, 20, 19, 0, 0, DateTimeKind.Utc);
        var teamId = Guid.NewGuid();
        var request = new ExternalMetricSyncRequest
        {
            TeamId = teamId,
            TeamName = "Alpha FC",
            TeamCountry = "Brazil",
            SofaScoreTeamId = 38,
            MaxMatches = 1,
            IncludeOverall = true,
            IncludeMatches = true,
            LocalMatches =
            [
                new ExternalMetricLocalMatch
                {
                    MatchId = Guid.NewGuid(),
                    HomeTeamId = teamId,
                    AwayTeamId = Guid.NewGuid(),
                    MatchDateUtc = matchDate
                }
            ]
        };

        var first = await service.FetchAsync(request);
        var second = await service.FetchAsync(request);

        Assert.Equal(5, first.RequestsMade);
        Assert.Equal(0, first.CacheHits);
        Assert.Equal(0, second.RequestsMade);
        Assert.Equal(5, second.CacheHits);
        Assert.Equal(5, handler.CallCount);
        Assert.Single(first.Matches);
        Assert.Contains(first.Metrics, metric => metric.Name == "Goals" && metric.MatchId is null);
        Assert.Contains(first.Metrics, metric => metric.Name == "GoalsScored" && metric.TeamId == request.TeamId);
        Assert.Contains(first.Metrics, metric => metric.Name == "Rating" && metric.MatchId == request.LocalMatches[0].MatchId);
        Assert.Contains(first.Metrics, metric =>
            metric.Name == "BallPossession" &&
            metric.TeamId == request.LocalMatches[0].HomeTeamId &&
            metric.Unit == "percent");
        Assert.Equal(5, await dbContext.ExternalImportSnapshots.CountAsync());
    }

    [Theory]
    [InlineData("SE Palmeiras", "Palmeiras", "Brazil")]
    [InlineData("FC Bayern München", "Bayern Munich", "Germany")]
    public async Task FetchAsync_ShouldResolveTeamWhenLocalNameUsesClubAffixes(
        string localTeamName,
        string sofaScoreTeamName,
        string country)
    {
        await using var dbContext = CreateContext();
        var handler = new ResolvingMetricHandler(sofaScoreTeamName, country);
        using var httpClient = new HttpClient(handler);
        var service = new SofaScoreMetricDataService(
            httpClient,
            Options.Create(new RapidApiOptions
            {
                Enabled = true,
                MetricsEnabled = true,
                ApiKey = "test-key",
                Host = "sofascore.p.rapidapi.com",
                BaseUrl = "https://sofascore.p.rapidapi.com/",
                CacheDurationMinutes = 60,
                CompletedMatchCacheDurationMinutes = 60,
                MinimumRequestIntervalSeconds = 0,
                MaxMetricRequestsPerRun = 10,
                MaxMatchesPerMetricSync = 5
            }),
            dbContext,
            NullLogger<SofaScoreMetricDataService>.Instance);

        var request = new ExternalMetricSyncRequest
        {
            TeamId = Guid.NewGuid(),
            TeamName = localTeamName,
            TeamCountry = country,
            MaxMatches = 0,
            IncludeOverall = true,
            IncludeMatches = false
        };

        var payload = await service.FetchAsync(request);

        Assert.Equal(38, payload.SofaScoreTeamId);
        Assert.Equal(4, payload.RequestsMade);
        Assert.Contains(payload.Metrics, metric => metric.Name == "Goals");
        Assert.Contains(payload.Metrics, metric => metric.Name == "GoalsScored");
    }

    private static SportingDataDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<SportingDataDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new SportingDataDbContext(options);
    }

    private sealed class MetricHandler : HttpMessageHandler
    {
        private static readonly long MatchTimestamp =
            new DateTimeOffset(2026, 5, 20, 19, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();

        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            var json = path switch
            {
                "/teams/get-last-matches" => $$"""
                    {
                      "events": [
                        {
                          "id": 9001,
                          "startTimestamp": {{MatchTimestamp}},
                          "hasEventPlayerStatistics": true,
                          "status": { "type": "finished" },
                          "homeTeam": { "id": 38 },
                          "awayTeam": { "id": 39 },
                          "tournament": {
                            "uniqueTournament": { "id": 8, "name": "LaLiga" }
                          },
                          "season": { "id": 77559, "name": "LaLiga 25/26" }
                        }
                      ]
                    }
                    """,
                "/teams/get-player-statistics" => """
                    {
                      "topPlayers": {
                        "goals": [
                          {
                            "player": { "id": 101, "name": "Joao Silva" },
                            "team": { "id": 38 },
                            "statistics": { "goals": 12, "appearances": 30 }
                          }
                        ]
                      }
                    }
                    """,
                "/teams/get-statistics" => """
                    {
                      "statistics": {
                        "goalsScored": 60,
                        "averageBallPossession": 55.4,
                        "matches": 38
                      }
                    }
                    """,
                "/matches/get-lineups" => """
                    {
                      "home": {
                        "players": [
                          {
                            "teamId": 38,
                            "player": { "id": 101, "name": "Joao Silva" },
                            "statistics": {
                              "minutesPlayed": 90,
                              "rating": 8.2,
                              "goals": 1
                            }
                          }
                        ]
                      },
                      "away": { "players": [] }
                    }
                    """,
                "/matches/get-statistics" => """
                    {
                      "statistics": [
                        {
                          "period": "ALL",
                          "groups": [
                            {
                              "statisticsItems": [
                                {
                                  "name": "Ball possession",
                                  "key": "ballPossession",
                                  "home": "55%",
                                  "away": "45%",
                                  "homeValue": 55,
                                  "awayValue": 45,
                                  "valueType": "percentage"
                                }
                              ]
                            }
                          ]
                        }
                      ]
                    }
                    """,
                _ => throw new InvalidOperationException($"Unexpected path: {path}")
            };

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class ResolvingMetricHandler(string teamName, string country) : HttpMessageHandler
    {
        private static readonly long MatchTimestamp =
            new DateTimeOffset(2026, 5, 20, 19, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();

        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            var json = path switch
            {
                "/search" => $$"""
                    {
                      "results": [
                        {
                          "type": "team",
                          "entity": {
                            "id": 38,
                            "name": "{{teamName}}",
                            "gender": "M",
                            "country": { "name": "{{country}}" },
                            "sport": { "name": "Football" }
                          }
                        },
                        {
                          "type": "team",
                          "entity": {
                            "id": 39,
                            "name": "{{teamName}} U20",
                            "gender": "M",
                            "country": { "name": "{{country}}" },
                            "sport": { "name": "Football" }
                          }
                        }
                      ]
                    }
                    """,
                "/teams/get-last-matches" => $$"""
                    {
                      "events": [
                        {
                          "id": 9001,
                          "startTimestamp": {{MatchTimestamp}},
                          "hasEventPlayerStatistics": true,
                          "status": { "type": "finished" },
                          "homeTeam": { "id": 38 },
                          "awayTeam": { "id": 39 },
                          "tournament": {
                            "uniqueTournament": { "id": 8, "name": "League" }
                          },
                          "season": { "id": 77559, "name": "League 25/26" }
                        }
                      ]
                    }
                    """,
                "/teams/get-player-statistics" => """
                    {
                      "topPlayers": {
                        "goals": [
                          {
                            "player": { "id": 101, "name": "Joao Silva" },
                            "team": { "id": 38 },
                            "statistics": { "goals": 12 }
                          }
                        ]
                      }
                    }
                    """,
                "/teams/get-statistics" => """
                    {
                      "statistics": {
                        "goalsScored": 60,
                        "matches": 38
                      }
                    }
                    """,
                _ => throw new InvalidOperationException($"Unexpected path: {path}")
            };

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}
