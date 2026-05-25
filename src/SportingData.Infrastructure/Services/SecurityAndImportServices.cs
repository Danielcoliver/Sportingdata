using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SportingData.Application.Abstractions;
using SportingData.Application.Models;
using SportingData.Domain.Entities;
using SportingData.Domain.Enums;

namespace SportingData.Infrastructure.Services;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "sportingdata-api";
    public string Audience { get; set; } = "sportingdata-client";
    public string SecretKey { get; set; } = "sportingdata-super-secret-key-for-dev-only";
    public int ExpirationMinutes { get; set; } = 120;
}

public sealed class ExternalProviderOptions
{
    public const string SectionName = "ExternalProvider";
    public bool UseSampleData { get; set; } = true;
    public bool FallbackToSampleDataOnError { get; set; } = true;
    public string Provider { get; set; } = "TheSportsDB";
    public string BaseUrl { get; set; } = "https://www.thesportsdb.com/api/v1/json/123/";
    public string League { get; set; } = "English Premier League";
    public string? Country { get; set; } = "England";
    public string Sport { get; set; } = "Soccer";
    public int MaxTeams { get; set; } = 4;
    public int MaxPlayersPerTeam { get; set; } = 5;
}

public sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _passwordHasher = new();

    public string HashPassword(User user, string password)
    {
        return _passwordHasher.HashPassword(user, password);
    }

    public bool VerifyPassword(User user, string hashedPassword, string password)
    {
        return _passwordHasher.VerifyHashedPassword(user, hashedPassword, password) != PasswordVerificationResult.Failed;
    }
}

public sealed class JwtTokenService(IOptions<JwtOptions> options) : IJwtTokenService
{
    public string GenerateToken(User user)
    {
        var jwtOptions = options.Value;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtOptions.Issuer,
            audience: jwtOptions.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(jwtOptions.ExpirationMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public sealed class ExternalSportsDataService(
    HttpClient httpClient,
    IOptions<ExternalProviderOptions> options) : IExternalSportsDataService
{
    public async Task<ExternalImportPayload> FetchAsync(bool useSampleData, CancellationToken cancellationToken = default)
    {
        var providerOptions = options.Value;
        if (useSampleData)
        {
            return BuildSamplePayload();
        }

        try
        {
            if (string.Equals(providerOptions.Provider, "TheSportsDB", StringComparison.OrdinalIgnoreCase))
            {
                return await FetchFromTheSportsDbAsync(providerOptions, cancellationToken);
            }

            return BuildSamplePayload();
        }
        catch
        {
            if (providerOptions.FallbackToSampleDataOnError)
            {
                return BuildSamplePayload();
            }

            throw;
        }
    }

    private async Task<ExternalImportPayload> FetchFromTheSportsDbAsync(
        ExternalProviderOptions providerOptions,
        CancellationToken cancellationToken)
    {
        httpClient.BaseAddress = new Uri(providerOptions.BaseUrl);

        var query = new List<string> { $"l={Uri.EscapeDataString(providerOptions.League)}" };
        if (!string.IsNullOrWhiteSpace(providerOptions.Country))
        {
            query.Add($"c={Uri.EscapeDataString(providerOptions.Country)}");
        }

        if (!string.IsNullOrWhiteSpace(providerOptions.Sport))
        {
            query.Add($"s={Uri.EscapeDataString(providerOptions.Sport)}");
        }

        var teamsResponse = await httpClient.GetFromJsonAsync<TheSportsDbTeamsResponse>(
            $"search_all_teams.php?{string.Join("&", query)}",
            cancellationToken);

        var sourceTeams = teamsResponse?.Teams?
            .Where(x => !string.IsNullOrWhiteSpace(x.TeamName))
            .Take(Math.Max(providerOptions.MaxTeams, 1))
            .ToList();

        if (sourceTeams is null || sourceTeams.Count == 0)
        {
            throw new InvalidOperationException("No teams were returned by the external sports provider.");
        }

        var payload = new ExternalImportPayload();
        var usedShortCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var mappings = new List<TeamMapping>();
        var uniqueMatches = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var sourceTeam in sourceTeams)
        {
            var shortCode = BuildShortCode(sourceTeam.TeamShort, sourceTeam.TeamName!, usedShortCodes);
            payload.Teams.Add(new TeamSeed
            {
                Name = sourceTeam.TeamName!,
                ShortCode = shortCode,
                Country = sourceTeam.Country ?? "Unknown",
                CoachName = sourceTeam.Manager ?? "Unknown"
            });

            mappings.Add(new TeamMapping(sourceTeam.IdTeam ?? string.Empty, sourceTeam.TeamName!, shortCode));
        }

        var mappingByName = mappings.ToDictionary(x => x.TeamName, x => x, StringComparer.OrdinalIgnoreCase);

        foreach (var mapping in mappings)
        {
            var playersResponse = await httpClient.GetFromJsonAsync<TheSportsDbPlayersResponse>(
                $"lookup_all_players.php?id={Uri.EscapeDataString(mapping.TeamId)}",
                cancellationToken);

            var players = playersResponse?.Players?
                .Where(x => !string.IsNullOrWhiteSpace(x.PlayerName))
                .Take(Math.Max(providerOptions.MaxPlayersPerTeam, 1))
                .ToList() ?? [];

            var shirtFallback = 1;
            foreach (var player in players)
            {
                payload.Players.Add(new PlayerSeed
                {
                    FullName = player.PlayerName!,
                    Position = player.Position ?? "Unknown",
                    ShirtNumber = ParseShirtNumber(player.ShirtNumber, shirtFallback++),
                    BirthDate = ParseBirthDate(player.DateBorn),
                    TeamShortCode = mapping.ShortCode
                });
            }

            payload.Metrics.Add(new MetricSeed
            {
                Name = "RosterSize",
                Value = players.Count,
                Unit = "players",
                Scope = MetricScope.Team,
                TeamShortCode = mapping.ShortCode,
                RecordedAtUtc = DateTime.UtcNow
            });

            var eventsResponse = await httpClient.GetFromJsonAsync<TheSportsDbEventsResponse>(
                $"eventslast.php?id={Uri.EscapeDataString(mapping.TeamId)}",
                cancellationToken);

            foreach (var sportsEvent in eventsResponse?.Results ?? [])
            {
                if (string.IsNullOrWhiteSpace(sportsEvent.HomeTeamName) ||
                    string.IsNullOrWhiteSpace(sportsEvent.AwayTeamName) ||
                    !mappingByName.TryGetValue(sportsEvent.HomeTeamName, out var homeTeam) ||
                    !mappingByName.TryGetValue(sportsEvent.AwayTeamName, out var awayTeam))
                {
                    continue;
                }

                var matchDateUtc = ParseMatchDate(sportsEvent.DateEvent, sportsEvent.EventTime);
                var dedupeKey = $"{homeTeam.ShortCode}|{awayTeam.ShortCode}|{matchDateUtc:O}";
                if (!uniqueMatches.Add(dedupeKey))
                {
                    continue;
                }

                payload.Matches.Add(new MatchSeed
                {
                    HomeTeamShortCode = homeTeam.ShortCode,
                    AwayTeamShortCode = awayTeam.ShortCode,
                    MatchDateUtc = matchDateUtc,
                    Competition = sportsEvent.LeagueName ?? providerOptions.League,
                    Venue = sportsEvent.Venue ?? "Unknown venue",
                    HomeScore = sportsEvent.HomeScore ?? 0,
                    AwayScore = sportsEvent.AwayScore ?? 0
                });
            }
        }

        return payload;
    }

    private static ExternalImportPayload BuildSamplePayload()
    {
        var recordedAt = DateTime.UtcNow;
        return new ExternalImportPayload
        {
            Teams =
            [
                new TeamSeed { Name = "Lions FC", ShortCode = "LIO", Country = "Brazil", CoachName = "Marcos Silva" },
                new TeamSeed { Name = "Wolves United", ShortCode = "WOL", Country = "Brazil", CoachName = "Ana Costa" }
            ],
            Players =
            [
                new PlayerSeed { FullName = "Joao Pereira", Position = "Forward", ShirtNumber = 9, BirthDate = new DateOnly(1998, 4, 14), TeamShortCode = "LIO" },
                new PlayerSeed { FullName = "Lucas Almeida", Position = "Midfielder", ShirtNumber = 8, BirthDate = new DateOnly(1999, 2, 2), TeamShortCode = "WOL" }
            ],
            Matches =
            [
                new MatchSeed
                {
                    HomeTeamShortCode = "LIO",
                    AwayTeamShortCode = "WOL",
                    MatchDateUtc = DateTime.UtcNow.AddDays(-3),
                    Competition = "State League",
                    Venue = "Central Arena",
                    HomeScore = 2,
                    AwayScore = 1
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
                    PlayerName = "Joao Pereira",
                    TeamShortCode = "LIO",
                    RecordedAtUtc = recordedAt
                },
                new MetricSeed
                {
                    Name = "Possession",
                    Value = 57,
                    Unit = "percent",
                    Scope = MetricScope.Team,
                    TeamShortCode = "LIO",
                    RecordedAtUtc = recordedAt
                }
            ]
        };
    }

    private static string BuildShortCode(string? providedShortCode, string teamName, ISet<string> usedShortCodes)
    {
        var candidate = new string((providedShortCode ?? string.Empty)
            .Where(char.IsLetterOrDigit)
            .Take(5)
            .ToArray())
            .ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(candidate))
        {
            candidate = new string(teamName
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(part => part[0])
                .Take(3)
                .ToArray())
                .ToUpperInvariant();
        }

        if (string.IsNullOrWhiteSpace(candidate))
        {
            candidate = "TEAM";
        }

        var unique = candidate;
        var suffix = 1;
        while (!usedShortCodes.Add(unique))
        {
            unique = $"{candidate[..Math.Min(candidate.Length, 3)]}{suffix}";
            suffix++;
        }

        return unique;
    }

    private static int ParseShirtNumber(string? shirtNumber, int fallback)
    {
        return int.TryParse(shirtNumber, out var parsed) && parsed > 0
            ? parsed
            : fallback;
    }

    private static DateOnly ParseBirthDate(string? dateBorn)
    {
        return DateOnly.TryParse(dateBorn, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : new DateOnly(2000, 1, 1);
    }

    private static DateTime ParseMatchDate(string? dateEvent, string? eventTime)
    {
        if (!string.IsNullOrWhiteSpace(dateEvent) &&
            DateOnly.TryParse(dateEvent, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            if (!string.IsNullOrWhiteSpace(eventTime))
            {
                var normalizedTime = eventTime.Replace("Z", string.Empty).Trim();
                if (TimeOnly.TryParse(normalizedTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
                {
                    return DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Utc);
                }
            }

            return DateTime.SpecifyKind(date.ToDateTime(new TimeOnly(12, 0)), DateTimeKind.Utc);
        }

        return DateTime.UtcNow;
    }

    private sealed record TeamMapping(string TeamId, string TeamName, string ShortCode);

    private sealed class TheSportsDbTeamsResponse
    {
        [JsonPropertyName("teams")]
        public List<TheSportsDbTeamItem>? Teams { get; set; }
    }

    private sealed class TheSportsDbTeamItem
    {
        [JsonPropertyName("idTeam")]
        public string? IdTeam { get; set; }

        [JsonPropertyName("strTeam")]
        public string? TeamName { get; set; }

        [JsonPropertyName("strTeamShort")]
        public string? TeamShort { get; set; }

        [JsonPropertyName("strCountry")]
        public string? Country { get; set; }

        [JsonPropertyName("strManager")]
        public string? Manager { get; set; }
    }

    private sealed class TheSportsDbPlayersResponse
    {
        [JsonPropertyName("player")]
        public List<TheSportsDbPlayerItem>? Players { get; set; }
    }

    private sealed class TheSportsDbPlayerItem
    {
        [JsonPropertyName("strPlayer")]
        public string? PlayerName { get; set; }

        [JsonPropertyName("strPosition")]
        public string? Position { get; set; }

        [JsonPropertyName("strNumber")]
        public string? ShirtNumber { get; set; }

        [JsonPropertyName("dateBorn")]
        public string? DateBorn { get; set; }
    }

    private sealed class TheSportsDbEventsResponse
    {
        [JsonPropertyName("results")]
        public List<TheSportsDbEventItem>? Results { get; set; }
    }

    private sealed class TheSportsDbEventItem
    {
        [JsonPropertyName("strHomeTeam")]
        public string? HomeTeamName { get; set; }

        [JsonPropertyName("strAwayTeam")]
        public string? AwayTeamName { get; set; }

        [JsonPropertyName("dateEvent")]
        public string? DateEvent { get; set; }

        [JsonPropertyName("strTime")]
        public string? EventTime { get; set; }

        [JsonPropertyName("strLeague")]
        public string? LeagueName { get; set; }

        [JsonPropertyName("strVenue")]
        public string? Venue { get; set; }

        [JsonPropertyName("intHomeScore")]
        public int? HomeScore { get; set; }

        [JsonPropertyName("intAwayScore")]
        public int? AwayScore { get; set; }
    }
}
