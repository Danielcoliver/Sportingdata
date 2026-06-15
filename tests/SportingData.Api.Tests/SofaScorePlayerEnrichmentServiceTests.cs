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

public sealed class SofaScorePlayerEnrichmentServiceTests
{
    [Fact]
    public async Task EnrichAsync_ShouldResolveTeamCacheSquadAndApplyPlayerProfile()
    {
        await using var dbContext = CreateContext();
        var handler = new SofaScoreHandler();
        using var httpClient = new HttpClient(handler);
        var service = CreateService(dbContext, httpClient);
        var payload = BuildPayload();

        var firstCount = await service.EnrichAsync(payload);
        var secondCount = await service.EnrichAsync(payload);

        var player = Assert.Single(payload.Players);
        Assert.Equal(1, firstCount);
        Assert.Equal(1, secondCount);
        Assert.Equal(2, handler.CallCount);
        Assert.True(handler.ReceivedApiKey);
        Assert.Equal(155997, player.SofaScorePlayerId);
        Assert.Equal("Brazil", player.Nationality);
        Assert.Equal(176, player.HeightCm);
        Assert.Equal("Right", player.PreferredFoot);
        Assert.Equal(2, await dbContext.ExternalImportSnapshots.CountAsync());
    }

    [Fact]
    public async Task EnrichAsync_ShouldSkipAmbiguousTeamSearch()
    {
        await using var dbContext = CreateContext();
        var handler = new AmbiguousTeamHandler();
        using var httpClient = new HttpClient(handler);
        var service = CreateService(dbContext, httpClient);
        var payload = BuildPayload();

        var count = await service.EnrichAsync(payload);

        Assert.Equal(0, count);
        Assert.Equal(1, handler.CallCount);
        Assert.Null(payload.Players.Single().SofaScorePlayerId);
    }

    private static SportingDataDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<SportingDataDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new SportingDataDbContext(options);
    }

    private static SofaScorePlayerEnrichmentService CreateService(
        SportingDataDbContext dbContext,
        HttpClient httpClient)
    {
        return new SofaScorePlayerEnrichmentService(
            httpClient,
            Options.Create(new RapidApiOptions
            {
                Enabled = true,
                ApiKey = "test-key",
                Host = "sofascore.p.rapidapi.com",
                BaseUrl = "https://sofascore.p.rapidapi.com/",
                CacheDurationMinutes = 60,
                MinimumRequestIntervalSeconds = 0,
                MaxTeamsPerImport = 10
            }),
            dbContext,
            NullLogger<SofaScorePlayerEnrichmentService>.Instance);
    }

    private static ExternalImportPayload BuildPayload()
    {
        return new ExternalImportPayload
        {
            Teams =
            [
                new TeamSeed
                {
                    Name = "Alpha FC",
                    ShortCode = "ALP",
                    Country = "Brazil",
                    CoachName = "Coach"
                }
            ],
            Players =
            [
                new PlayerSeed
                {
                    FullName = "Joao Silva",
                    Position = "Forward",
                    ShirtNumber = 9,
                    BirthDate = new DateOnly(2000, 1, 2),
                    TeamShortCode = "ALP"
                }
            ]
        };
    }

    private sealed class SofaScoreHandler : HttpMessageHandler
    {
        public int CallCount { get; private set; }
        public bool ReceivedApiKey { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            ReceivedApiKey |= request.Headers.Contains("X-RapidAPI-Key");
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            var json = path.EndsWith("/search", StringComparison.OrdinalIgnoreCase)
                ? """
                  {
                    "results": [
                      {
                        "type": "team",
                        "entity": {
                          "id": 38,
                          "name": "Alpha FC",
                          "country": { "name": "Brazil" },
                          "sport": { "name": "Football" },
                          "gender": "M"
                        }
                      }
                    ]
                  }
                  """
                : """
                  {
                    "players": [
                      {
                        "player": {
                          "id": 155997,
                          "name": "Joao Silva",
                          "dateOfBirthTimestamp": 946771200,
                          "country": { "name": "Brazil" },
                          "height": 176,
                          "preferredFoot": "Right"
                        }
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

    private sealed class AmbiguousTeamHandler : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            const string json = """
                                {
                                  "results": [
                                    {
                                      "type": "team",
                                      "entity": {
                                        "id": 38,
                                        "name": "Alpha FC",
                                        "sport": { "name": "Football" }
                                      }
                                    },
                                    {
                                      "type": "team",
                                      "entity": {
                                        "id": 39,
                                        "name": "Alpha FC",
                                        "sport": { "name": "Football" }
                                      }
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
