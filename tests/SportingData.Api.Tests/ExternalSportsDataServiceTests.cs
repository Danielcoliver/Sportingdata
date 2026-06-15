using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SportingData.Application.Common;
using SportingData.Infrastructure.Persistence;
using SportingData.Infrastructure.Services;
using Xunit;

namespace SportingData.Api.Tests;

public sealed class ExternalSportsDataServiceTests
{
    [Fact]
    public async Task FetchAsync_ShouldCacheByCompetitionAndSeasonAndMapCoachAndSquad()
    {
        var options = new DbContextOptionsBuilder<SportingDataDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new SportingDataDbContext(options);
        var handler = new FootballDataHandler();
        using var httpClient = new HttpClient(handler);
        var providerOptions = Options.Create(new ExternalProviderOptions
        {
            Provider = "FootballData",
            BaseUrl = "https://api.football-data.org/v4/",
            ApiToken = "test-token",
            CacheDurationMinutes = 60,
            MinimumRequestIntervalSeconds = 0
        });
        var service = new ExternalSportsDataService(httpClient, providerOptions, dbContext);

        var firstPayload = await service.FetchAsync(false, default, "PL", 2025);
        var secondPayload = await service.FetchAsync(false, default, "PL", 2025);
        var otherSeasonPayload = await service.FetchAsync(false, default, "PL", 2024);

        Assert.Equal(6, handler.CallCount);
        Assert.Equal("PL", firstPayload.CompetitionCode);
        Assert.Equal(2025, firstPayload.Season);
        Assert.Equal(2024, otherSeasonPayload.Season);
        Assert.Equal("Coach One", firstPayload.Teams.Single().CoachName);
        Assert.Equal("Player One", firstPayload.Players.Single().FullName);
        Assert.Equal(9, firstPayload.Players.Single().ShirtNumber);
        Assert.Equal(firstPayload.Players.Single().FullName, secondPayload.Players.Single().FullName);
        Assert.Equal("PL", secondPayload.CompetitionCode);
        Assert.Equal(2025, secondPayload.Season);
        Assert.False(firstPayload.FromCache);
        Assert.True(secondPayload.FromCache);
        Assert.Equal(2, await dbContext.ExternalImportSnapshots.CountAsync());
    }

    [Fact]
    public async Task FetchAsync_ShouldRequireCompetitionAndSeason()
    {
        var options = new DbContextOptionsBuilder<SportingDataDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new SportingDataDbContext(options);
        using var httpClient = new HttpClient(new FootballDataHandler());
        var service = new ExternalSportsDataService(
            httpClient,
            Options.Create(new ExternalProviderOptions()),
            dbContext);

        await Assert.ThrowsAsync<BadRequestException>(() => service.FetchAsync(false));
    }

    [Fact]
    public void CompetitionCatalog_ShouldExposeTheTwelveSupportedCompetitions()
    {
        var competitions = ImportCompetitionCatalog.GetAll();

        Assert.Equal(12, competitions.Count);
        Assert.Contains(competitions, competition => competition.Code == "BSA");
        Assert.Contains(competitions, competition => competition.Code == "PL");
        Assert.Equal(2026, ImportCompetitionCatalog.ValidateSeason("WC", 2026));
        Assert.Throws<BadRequestException>(() => ImportCompetitionCatalog.ValidateCode("INVALID"));
        Assert.Throws<BadRequestException>(() => ImportCompetitionCatalog.ValidateSeason("WC", 2025));
    }

    [Fact]
    public async Task FetchAsync_ShouldSkipWorldCupMatchesWithUndecidedTeams()
    {
        var options = new DbContextOptionsBuilder<SportingDataDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new SportingDataDbContext(options);
        using var httpClient = new HttpClient(new WorldCupFootballDataHandler());
        var providerOptions = Options.Create(new ExternalProviderOptions
        {
            Provider = "FootballData",
            BaseUrl = "https://api.football-data.org/v4/",
            ApiToken = "test-token",
            CacheDurationMinutes = 60,
            MinimumRequestIntervalSeconds = 0
        });
        var service = new ExternalSportsDataService(httpClient, providerOptions, dbContext);

        var payload = await service.FetchAsync(false, default, "WC", 2026);

        Assert.Equal("WC", payload.CompetitionCode);
        Assert.Equal(2026, payload.Season);
        Assert.Equal(2, payload.Teams.Count);
        var match = Assert.Single(payload.Matches);
        Assert.Equal("ALP", match.HomeTeamShortCode);
        Assert.Equal("BET", match.AwayTeamShortCode);
    }

    [Fact]
    public void WorldCupThirdPlaceMatrix_ShouldContainAllOfficialCombinations()
    {
        var assignments = WorldCupThirdPlaceMatrix.GetAll();

        Assert.Equal(495, assignments.Count);
        Assert.Equal("EJIFHGLK", assignments["EFGHIJKL"]);
        Assert.Equal(
            "EJIFHGLK",
            WorldCupThirdPlaceMatrix.Resolve(["E", "F", "G", "H", "I", "J", "K", "L"]));
        Assert.Throws<ArgumentException>(() =>
            WorldCupThirdPlaceMatrix.Resolve(["A", "B", "C"]));
    }

    [Fact]
    public async Task GetTournamentAsync_ShouldExposeStagesStandingsRulesAndUseCache()
    {
        var options = new DbContextOptionsBuilder<SportingDataDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new SportingDataDbContext(options);
        var handler = new TournamentFootballDataHandler();
        using var httpClient = new HttpClient(handler);
        var service = new ExternalSportsDataService(
            httpClient,
            Options.Create(new ExternalProviderOptions
            {
                Provider = "FootballData",
                BaseUrl = "https://api.football-data.org/v4/",
                ApiToken = "test-token",
                CacheDurationMinutes = 60,
                MinimumRequestIntervalSeconds = 0
            }),
            dbContext);

        var first = await service.GetTournamentAsync("WC", 2026);
        var second = await service.GetTournamentAsync("WC", 2026);

        Assert.Equal(2, handler.CallCount);
        Assert.False(first.FromCache);
        Assert.True(second.FromCache);
        Assert.Equal("WORLD_CUP_2026", first.Format);
        Assert.Equal(2, first.Teams.Count);
        Assert.Equal(2, first.Teams.Select(team => team.DisplayCode).Distinct().Count());
        Assert.Contains(first.Teams, team => team.DisplayCode == "ALP");
        Assert.Contains(first.Teams, team => team.DisplayCode == "BET");
        Assert.Equal(2, first.Matches.Count);
        Assert.Equal("GROUP_STAGE", first.Matches[0].Stage);
        Assert.Equal("GROUP_A", first.Matches[0].Group);
        Assert.Null(first.Matches[1].HomeTeamId);
        Assert.Equal(2, first.Standings.Count);
        Assert.Equal(495, first.ThirdPlaceAssignments.Count);
        Assert.Equal(["A", "B", "D", "E", "G", "I", "K", "L"], first.ThirdPlaceTargetGroups);
        Assert.Single(await dbContext.ExternalImportSnapshots.ToListAsync());
    }

    [Fact]
    public async Task GetTournamentAsync_ShouldRejectUnsupportedCompetition()
    {
        var options = new DbContextOptionsBuilder<SportingDataDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new SportingDataDbContext(options);
        using var httpClient = new HttpClient(new TournamentFootballDataHandler());
        var service = new ExternalSportsDataService(
            httpClient,
            Options.Create(new ExternalProviderOptions()),
            dbContext);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.GetTournamentAsync("BSA", 2025));
    }

    private sealed class FootballDataHandler : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            var json = path.EndsWith("/teams", StringComparison.OrdinalIgnoreCase)
                ? """
                  {
                    "teams": [
                      {
                        "id": 1,
                        "name": "Alpha FC",
                        "shortName": "Alpha",
                        "tla": "ALP",
                        "crest": "https://example.test/alpha.svg",
                        "area": { "name": "England" },
                        "coach": { "name": "Coach One" },
                        "squad": [
                          {
                            "name": "Player One",
                            "position": "Offence",
                            "dateOfBirth": "2000-01-02",
                            "shirtNumber": 9
                          }
                        ]
                      }
                    ]
                  }
                  """
                : path.EndsWith("/standings", StringComparison.OrdinalIgnoreCase)
                    ? """{ "standings": [] }"""
                    : """{ "matches": [] }""";

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class WorldCupFootballDataHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            var json = path.EndsWith("/teams", StringComparison.OrdinalIgnoreCase)
                ? """
                  {
                    "teams": [
                      { "id": 1, "name": "Alpha", "shortName": "Alpha", "tla": "ALP" },
                      { "id": 2, "name": "Beta", "shortName": "Beta", "tla": "BET" }
                    ]
                  }
                  """
                : path.EndsWith("/standings", StringComparison.OrdinalIgnoreCase)
                    ? """{ "standings": [] }"""
                    : """
                      {
                        "matches": [
                          {
                            "utcDate": "2026-06-11T18:00:00Z",
                            "homeTeam": { "id": null, "name": null },
                            "awayTeam": { "id": 2, "name": "Beta", "tla": "BET" },
                            "competition": { "name": "FIFA World Cup" },
                            "score": { "fullTime": { "home": null, "away": null } }
                          },
                          {
                            "utcDate": "2026-06-12T18:00:00Z",
                            "homeTeam": { "id": 1, "name": "Alpha", "tla": "ALP" },
                            "awayTeam": { "id": 2, "name": "Beta", "tla": "BET" },
                            "competition": { "name": "FIFA World Cup" },
                            "score": { "fullTime": { "home": null, "away": null } }
                          }
                        ]
                      }
                      """;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class TournamentFootballDataHandler : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            var json = path.EndsWith("/standings", StringComparison.OrdinalIgnoreCase)
                ? """
                  {
                    "standings": [
                      {
                        "type": "TOTAL",
                        "table": [
                          {
                            "position": 1,
                            "team": { "id": 1, "name": "Alpha", "shortName": "Alpha", "tla": "DUP" },
                            "playedGames": 3,
                            "won": 2,
                            "draw": 1,
                            "lost": 0,
                            "points": 7,
                            "goalsFor": 5,
                            "goalsAgainst": 2,
                            "goalDifference": 3
                          },
                          {
                            "position": 2,
                            "team": { "id": 2, "name": "Beta", "shortName": "Beta", "tla": "DUP" },
                            "playedGames": 3,
                            "won": 1,
                            "draw": 1,
                            "lost": 1,
                            "points": 4,
                            "goalsFor": 3,
                            "goalsAgainst": 3,
                            "goalDifference": 0
                          }
                        ]
                      }
                    ]
                  }
                  """
                : """
                  {
                    "matches": [
                      {
                        "id": 1001,
                        "utcDate": "2026-06-11T18:00:00Z",
                        "status": "TIMED",
                        "stage": "GROUP_STAGE",
                        "group": "GROUP_A",
                        "matchday": 1,
                        "homeTeam": { "id": 1, "name": "Alpha", "shortName": "Alpha", "tla": "DUP" },
                        "awayTeam": { "id": 2, "name": "Beta", "shortName": "Beta", "tla": "DUP" },
                        "score": { "winner": null, "fullTime": { "home": null, "away": null } }
                      },
                      {
                        "id": 1002,
                        "utcDate": "2026-06-28T18:00:00Z",
                        "status": "SCHEDULED",
                        "stage": "LAST_32",
                        "group": null,
                        "matchday": null,
                        "homeTeam": { "id": null, "name": null, "tla": null },
                        "awayTeam": { "id": 2, "name": "Beta", "shortName": "Beta", "tla": "DUP" },
                        "score": { "winner": null, "fullTime": { "home": null, "away": null } }
                      }
                    ]
                  }
                  """;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}
