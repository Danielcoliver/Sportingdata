using System.Reflection;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SportingData.Api.Controllers;
using SportingData.Api.Middleware;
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

        await Assert.ThrowsAsync<UnauthorizedException>(() => service.LoginAsync(new LoginRequest
        {
            Email = "coach@sportingdata.local",
            Password = "WrongPass1!"
        }));
    }

    [Fact]
    public void AuthResponse_ShouldNotSerializeToken()
    {
        var json = JsonSerializer.Serialize(new AuthResponse
        {
            UserId = Guid.NewGuid(),
            FullName = "Ana Analyst",
            Email = "ana@sportingdata.local",
            Role = UserRole.Analyst,
            Token = "sensitive-token"
        });

        Assert.DoesNotContain("sensitive-token", json);
        Assert.DoesNotContain("Token", json);
    }

    [Fact]
    public async Task AuthController_Login_ShouldSetSecureHttpOnlySessionCookie()
    {
        var controller = new AuthController(
            new FakeAuthService(new AuthResponse
            {
                UserId = Guid.NewGuid(),
                FullName = "Ana Analyst",
                Email = "ana@sportingdata.local",
                Role = UserRole.Analyst,
                Token = "token-for-cookie"
            }),
            Options.Create(new JwtOptions { ExpirationMinutes = 120 }),
            new FakeWebHostEnvironment(Environments.Production));
        var httpContext = new DefaultHttpContext();
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        var response = await controller.Login(new LoginRequest
        {
            Email = "ana@sportingdata.local",
            Password = "SportingData123!",
            RememberSession = true
        }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(response.Result);
        var payload = Assert.IsType<AuthResponse>(ok.Value);
        var serializedPayload = JsonSerializer.Serialize(payload);
        var setCookie = httpContext.Response.Headers.SetCookie.ToString();

        Assert.DoesNotContain("token-for-cookie", serializedPayload);
        Assert.Contains($"{AuthCookies.Session}=token-for-cookie", setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("max-age", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AuthController_Session_ShouldReturnUserFromClaims()
    {
        var userId = Guid.NewGuid();
        var controller = new AuthController(
            new FakeAuthService(new AuthResponse()),
            Options.Create(new JwtOptions { ExpirationMinutes = 120 }),
            new FakeWebHostEnvironment(Environments.Production));
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, "ana@sportingdata.local"),
                new Claim(ClaimTypes.Name, "Ana Analyst"),
                new Claim(ClaimTypes.Role, UserRole.Analyst.ToString())
            ], "Bearer"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        var response = controller.Session();

        var ok = Assert.IsType<OkObjectResult>(response.Result);
        var payload = Assert.IsType<AuthResponse>(ok.Value);
        Assert.Equal(userId, payload.UserId);
        Assert.Equal("ana@sportingdata.local", payload.Email);
        Assert.Equal("Ana Analyst", payload.FullName);
        Assert.Equal(UserRole.Analyst, payload.Role);
    }

    [Fact]
    public async Task CreateTeam_ShouldRejectDuplicateShortCode()
    {
        await using var context = CreateContext();
        var service = new TeamService(new TeamRepository(context), context);

        await service.CreateAsync(new TeamRequest
        {
            Name = "Lions FC",
            ShortCode = "LIO",
            Country = "Brazil",
            CoachName = "Marcos Silva"
        });

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(new TeamRequest
        {
            Name = "Lions Academy",
            ShortCode = "lio",
            Country = "Brazil",
            CoachName = "Ana Costa"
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
    public async Task CreateMatch_ShouldAllowScheduledMatchWithoutScore()
    {
        await using var context = CreateContext();
        var teamRepository = new TeamRepository(context);
        var teamService = new TeamService(teamRepository, context);
        var matchService = new MatchService(new MatchRepository(context), teamRepository, context);
        var homeTeam = await CreateTeamAsync(teamService, "Lions FC", "LIO");
        var awayTeam = await CreateTeamAsync(teamService, "Wolves United", "WOL");

        var created = await matchService.CreateAsync(new MatchRequest
        {
            HomeTeamId = homeTeam.Id,
            AwayTeamId = awayTeam.Id,
            MatchDateUtc = DateTime.UtcNow.AddDays(2),
            Competition = "State League",
            Venue = "Central Arena"
        });

        Assert.Null(created.HomeScore);
        Assert.Null(created.AwayScore);
    }

    [Fact]
    public async Task CreateMatch_ShouldRejectPartialScore()
    {
        await using var context = CreateContext();
        var teamRepository = new TeamRepository(context);
        var teamService = new TeamService(teamRepository, context);
        var matchService = new MatchService(new MatchRepository(context), teamRepository, context);
        var homeTeam = await CreateTeamAsync(teamService, "Lions FC", "LIO");
        var awayTeam = await CreateTeamAsync(teamService, "Wolves United", "WOL");

        await Assert.ThrowsAsync<ConflictException>(() => matchService.CreateAsync(new MatchRequest
        {
            HomeTeamId = homeTeam.Id,
            AwayTeamId = awayTeam.Id,
            MatchDateUtc = DateTime.UtcNow.AddDays(2),
            Competition = "State League",
            Venue = "Central Arena",
            HomeScore = 1
        }));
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
    public async Task CreateMetric_ShouldRejectReferencesOutsideSelectedScope()
    {
        await using var context = CreateContext();
        var teamRepository = new TeamRepository(context);
        var playerRepository = new PlayerRepository(context);
        var matchRepository = new MatchRepository(context);
        var teamService = new TeamService(teamRepository, context);
        var team = await CreateTeamAsync(teamService, "Lions FC", "LIO");
        var player = new Player
        {
            FullName = "Ana Player",
            Position = "Forward",
            ShirtNumber = 9,
            BirthDate = new DateOnly(2000, 1, 1),
            TeamId = team.Id
        };
        await context.Players.AddAsync(player);
        await context.SaveChangesAsync();

        var metricService = new MetricService(
            new MetricRepository(context),
            playerRepository,
            teamRepository,
            matchRepository,
            context);

        await Assert.ThrowsAsync<ConflictException>(() => metricService.CreateAsync(new MetricRequest
        {
            Name = "Goals",
            Value = 1,
            Unit = "goals",
            Scope = MetricScope.Player,
            PlayerId = player.Id,
            TeamId = team.Id,
            RecordedAtUtc = DateTime.UtcNow
        }));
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

        var exception = await Assert.ThrowsAsync<ExternalProviderException>(() => service.ImportAsync(false));

        Assert.Contains("returned no data", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ImportAsync_ShouldNotEnrichSampleData()
    {
        await using var context = CreateContext();
        var enrichmentService = new CountingPlayerProfileEnrichmentService();
        var service = new ImportService(
            new FakeExternalSportsDataService(new ExternalImportPayload
            {
                Teams =
                [
                    new TeamSeed
                    {
                        Name = "Sample FC",
                        ShortCode = "SAM",
                        Country = "Brazil",
                        CoachName = "Sample Coach"
                    }
                ]
            }),
            new TeamRepository(context),
            new PlayerRepository(context),
            new MatchRepository(context),
            new MetricRepository(context),
            context,
            enrichmentService);

        await service.ImportAsync(true);

        Assert.Equal(0, enrichmentService.CallCount);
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
    public async Task ImportAsync_ShouldNotOverwriteAnotherTeamWhenShortCodeCollides()
    {
        await using var context = CreateContext();
        var bayern = new Team
        {
            Name = "FC Bayern München",
            ShortCode = "FCB",
            Country = "Germany",
            CoachName = "Vincent Kompany",
            CrestUrl = "https://crests.example/bayern.png"
        };
        await context.Teams.AddAsync(bayern);
        await context.SaveChangesAsync();

        var payload = new ExternalImportPayload
        {
            Teams =
            [
                new TeamSeed
                {
                    Name = "FC Barcelona",
                    ShortCode = "FCB",
                    Country = "Spain",
                    CoachName = "Hansi Flick",
                    CrestUrl = "https://crests.example/barcelona.png"
                }
            ],
            Players =
            [
                new PlayerSeed
                {
                    FullName = "Barcelona Player",
                    Position = "Forward",
                    ShirtNumber = 9,
                    BirthDate = new DateOnly(2000, 1, 1),
                    TeamShortCode = "FCB"
                }
            ],
            Metrics =
            [
                new MetricSeed
                {
                    Name = "LeaguePoints",
                    Value = 12,
                    Unit = "points",
                    Scope = MetricScope.Team,
                    TeamShortCode = "FCB",
                    RecordedAtUtc = DateTime.UtcNow
                }
            ]
        };

        var service = CreateImportService(context, payload);

        await service.ImportAsync(false);

        var teams = await context.Teams.OrderBy(team => team.Name).ToListAsync();
        var persistedBayern = teams.Single(team => team.Name == bayern.Name);
        var barcelona = teams.Single(team => team.Name == "FC Barcelona");
        var player = await context.Players.SingleAsync();
        var metric = await context.Metrics.SingleAsync();

        Assert.Equal("FCB", persistedBayern.ShortCode);
        Assert.Equal("Vincent Kompany", persistedBayern.CoachName);
        Assert.Equal("https://crests.example/bayern.png", persistedBayern.CrestUrl);
        Assert.Equal("BAR", barcelona.ShortCode);
        Assert.Equal(barcelona.Id, player.TeamId);
        Assert.Equal(barcelona.Id, metric.TeamId);
    }

    [Fact]
    public async Task ImportAsync_ShouldMatchExistingTeamByNameWhenProviderCodeChanges()
    {
        await using var context = CreateContext();
        var barcelona = new Team
        {
            Name = "FC Barcelona",
            ShortCode = "BAR",
            Country = "Spain",
            CoachName = "Old Coach",
            CrestUrl = "https://crests.example/old.png"
        };
        await context.Teams.AddAsync(barcelona);
        await context.SaveChangesAsync();

        var payload = new ExternalImportPayload
        {
            Teams =
            [
                new TeamSeed
                {
                    Name = "FC Barcelona",
                    ShortCode = "FCB",
                    Country = "Spain",
                    CoachName = "Hansi Flick",
                    CrestUrl = "https://crests.example/barcelona.png"
                }
            ]
        };

        var service = CreateImportService(context, payload);

        await service.ImportAsync(false);

        var persisted = await context.Teams.SingleAsync();
        Assert.Equal(barcelona.Id, persisted.Id);
        Assert.Equal("BAR", persisted.ShortCode);
        Assert.Equal("Hansi Flick", persisted.CoachName);
        Assert.Equal("https://crests.example/barcelona.png", persisted.CrestUrl);
    }

    [Fact]
    public async Task ImportAsync_ShouldReportDistinctKnownCoaches()
    {
        await using var context = CreateContext();
        var payload = new ExternalImportPayload
        {
            Teams =
            [
                new TeamSeed { Name = "Lions FC", ShortCode = "LIO", Country = "Brazil", CoachName = "Ana Costa" },
                new TeamSeed { Name = "Wolves FC", ShortCode = "WOL", Country = "Brazil", CoachName = "Ana Costa" },
                new TeamSeed { Name = "Bears FC", ShortCode = "BEA", Country = "Brazil", CoachName = "Unknown" }
            ]
        };
        var service = new ImportService(
            new FakeExternalSportsDataService(payload),
            new TeamRepository(context),
            new PlayerRepository(context),
            new MatchRepository(context),
            new MetricRepository(context),
            context);

        var summary = await service.ImportAsync(false);

        Assert.Equal(1, summary.CoachesFound);
    }

    [Fact]
    public async Task ImportAsync_ShouldStoreOnlyTheReferenceRequiredByMetricScope()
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
            Players =
            [
                new PlayerSeed
                {
                    FullName = "Ana Player",
                    Position = "Forward",
                    ShirtNumber = 9,
                    BirthDate = new DateOnly(2000, 1, 1),
                    TeamShortCode = "LIO"
                }
            ],
            Metrics =
            [
                new MetricSeed
                {
                    Name = "Goals",
                    Value = 2,
                    Unit = "goals",
                    Scope = MetricScope.Player,
                    PlayerName = "Ana Player",
                    TeamShortCode = "LIO",
                    RecordedAtUtc = DateTime.UtcNow
                }
            ]
        };

        var service = CreateImportService(context, payload);

        await service.ImportAsync(false);

        var metric = await context.Metrics.SingleAsync();
        Assert.NotNull(metric.PlayerId);
        Assert.Null(metric.TeamId);
        Assert.Null(metric.MatchId);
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
        var archivedMetrics = await context.Metrics
            .IgnoreQueryFilters()
            .Where(metric => metric.IsArchived)
            .ToListAsync();

        Assert.Single(activeMetrics);
        Assert.Single(archivedMetrics);
        Assert.Equal(60, activeMetrics[0].Value);
    }

    [Fact]
    public async Task ImportAsync_ShouldUpdateExistingPlayerWithEnrichedProfileWithoutDuplicating()
    {
        await using var context = CreateContext();
        var team = new Team
        {
            Name = "Lions FC",
            ShortCode = "LIO",
            Country = "Brazil",
            CoachName = "Coach"
        };
        var player = new Player
        {
            FullName = "Ana Player",
            Position = "Forward",
            ShirtNumber = 9,
            BirthDate = new DateOnly(2000, 1, 1),
            Team = team
        };
        await context.AddRangeAsync(team, player);
        await context.SaveChangesAsync();

        var payload = new ExternalImportPayload
        {
            Teams =
            [
                new TeamSeed
                {
                    Name = team.Name,
                    ShortCode = team.ShortCode,
                    Country = team.Country,
                    CoachName = team.CoachName
                }
            ],
            Players =
            [
                new PlayerSeed
                {
                    FullName = player.FullName,
                    Position = player.Position,
                    ShirtNumber = player.ShirtNumber,
                    BirthDate = player.BirthDate,
                    TeamShortCode = team.ShortCode,
                    SofaScorePlayerId = 12345,
                    Nationality = "Brazil",
                    HeightCm = 170,
                    PreferredFoot = "Left"
                }
            ]
        };

        var service = new ImportService(
            new FakeExternalSportsDataService(payload),
            new TeamRepository(context),
            new PlayerRepository(context),
            new MatchRepository(context),
            new MetricRepository(context),
            context,
            new FakePlayerProfileEnrichmentService(1));

        var summary = await service.ImportAsync(false);

        var persistedPlayer = await context.Players.SingleAsync();
        Assert.Equal(0, summary.PlayersImported);
        Assert.Equal(1, summary.PlayersEnriched);
        Assert.Equal(12345, persistedPlayer.SofaScorePlayerId);
        Assert.Equal("Brazil", persistedPlayer.Nationality);
        Assert.Equal(170, persistedPlayer.HeightCm);
        Assert.Equal("Left", persistedPlayer.PreferredFoot);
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

    [Fact]
    public void TournamentsController_ShouldRequireAdministratorPolicy()
    {
        var authorizeAttribute = typeof(TournamentsController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorizeAttribute);
        Assert.Equal(AppPolicies.AdministratorOnly, authorizeAttribute!.Policy);
    }

    [Fact]
    public void CompetitionCatalogEndpoint_ShouldAllowAnonymousAccess()
    {
        var method = typeof(ImportsController).GetMethod(nameof(ImportsController.GetCompetitions));

        Assert.NotNull(method);
        Assert.NotNull(method!.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [Theory]
    [InlineData(typeof(BadRequestException), StatusCodes.Status400BadRequest)]
    [InlineData(typeof(UnauthorizedException), StatusCodes.Status401Unauthorized)]
    [InlineData(typeof(ForbiddenException), StatusCodes.Status403Forbidden)]
    public async Task ExceptionMiddleware_ShouldUseExpectedStatus(
        Type exceptionType,
        int expectedStatusCode)
    {
        var exception = (Exception)Activator.CreateInstance(exceptionType, "Access denied.")!;
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw exception,
            NullLogger<ExceptionHandlingMiddleware>.Instance);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(expectedStatusCode, context.Response.StatusCode);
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

    private static Task<TeamResponse> CreateTeamAsync(TeamService service, string name, string shortCode)
    {
        return service.CreateAsync(new TeamRequest
        {
            Name = name,
            ShortCode = shortCode,
            Country = "Brazil",
            CoachName = "Test Coach"
        });
    }

    private static ImportService CreateImportService(
        SportingDataDbContext context,
        ExternalImportPayload payload)
    {
        return new ImportService(
            new FakeExternalSportsDataService(payload),
            new TeamRepository(context),
            new PlayerRepository(context),
            new MatchRepository(context),
            new MetricRepository(context),
            context);
    }

    private sealed class FakeJwtTokenService : IJwtTokenService
    {
        public string GenerateToken(User user) => $"token-for-{user.Email}";
    }

    private sealed class FakeAuthService(AuthResponse response) : IAuthService
    {
        public Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(response);

        public Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(response);
    }

    private sealed class FakeWebHostEnvironment(string environmentName) : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "SportingData.Api.Tests";
        public string WebRootPath { get; set; } = string.Empty;
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class FakeExternalSportsDataService(ExternalImportPayload payload) : IExternalSportsDataService
    {
        public Task<ExternalImportPayload> FetchAsync(
            bool useSampleData,
            CancellationToken cancellationToken = default,
            string? competitionCode = null,
            int? season = null)
            => Task.FromResult(payload);

        public Task<TournamentDataResponse> GetTournamentAsync(
            string competitionCode,
            int season,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new TournamentDataResponse
            {
                CompetitionCode = competitionCode,
                Season = season
            });
    }

    private sealed class FakePlayerProfileEnrichmentService(int enrichedCount)
        : IPlayerProfileEnrichmentService
    {
        public Task<int> EnrichAsync(
            ExternalImportPayload payload,
            CancellationToken cancellationToken = default)
            => Task.FromResult(enrichedCount);
    }

    private sealed class CountingPlayerProfileEnrichmentService
        : IPlayerProfileEnrichmentService
    {
        public int CallCount { get; private set; }

        public Task<int> EnrichAsync(
            ExternalImportPayload payload,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            return Task.FromResult(0);
        }
    }
}
