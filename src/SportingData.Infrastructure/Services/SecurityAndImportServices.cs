using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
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
    public bool FallbackToSampleDataOnError { get; set; } = false;
    public string Provider { get; set; } = "FootballData";
    public string BaseUrl { get; set; } = "https://api.football-data.org/v4/";
    public string ApiToken { get; set; } = string.Empty;
    public string CompetitionCode { get; set; } = "PL";
    public int Season { get; set; } = 2025;
    public int MaxMatches { get; set; } = 16;
    public string LeagueName { get; set; } = "Premier League";
    public string Sport { get; set; } = "football";
    public string Locale { get; set; } = "en";
    public string SofaScoreBaseUrl { get; set; } = "https://www.sofascore.com/api/v1/";
    public string GoogleSearchBaseUrl { get; set; } = "https://www.google.com/search";
    public int WindowPastDays { get; set; } = 90;
    public int WindowFutureDays { get; set; } = 90;
    public bool UseGoogleSupplement { get; set; } = true;
    public int? SofaScoreUniqueTournamentId { get; set; }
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
            ExternalImportPayload payload;
            if (string.Equals(providerOptions.Provider, "SofaScoreGoogleScraper", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(providerOptions.Provider, "SofaScoreGoogle", StringComparison.OrdinalIgnoreCase))
            {
                payload = await FetchFromSofaScoreGoogleWithFallbackAsync(providerOptions, cancellationToken);
            }
            else if (string.Equals(providerOptions.Provider, "FootballData", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(providerOptions.Provider, "football-data.org", StringComparison.OrdinalIgnoreCase))
            {
                payload = await FetchFromFootballDataAsync(providerOptions, cancellationToken);
            }
            else
            {
                payload = BuildSamplePayload();
            }

            EnsurePayloadHasData(payload, providerOptions.Provider);
            return payload;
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

    private async Task<ExternalImportPayload> FetchFromSofaScoreGoogleWithFallbackAsync(
        ExternalProviderOptions providerOptions,
        CancellationToken cancellationToken)
    {
        var issues = new List<string>();

        try
        {
            var payload = await FetchFromSofaScoreAndGoogleAsync(providerOptions, cancellationToken);
            if (HasSeedData(payload))
            {
                return payload;
            }

            issues.Add("SofaScore and Google did not return any fixtures for the configured league and date window.");
        }
        catch (HttpRequestException exception)
        {
            issues.Add(SummarizeHttpRequestFailure("SofaScore/Google", exception));
        }
        catch (Exception exception)
        {
            issues.Add($"SofaScore/Google: {exception.Message}");
        }

        if (string.IsNullOrWhiteSpace(providerOptions.ApiToken))
        {
            issues.Add("football-data.org token is not configured.");
        }
        else
        {
            try
            {
                var payload = await FetchFromFootballDataAsync(providerOptions, cancellationToken);
                if (HasSeedData(payload))
                {
                    return payload;
                }

                issues.Add("football-data.org returned an empty payload for the configured competition.");
            }
            catch (HttpRequestException exception)
            {
                issues.Add(SummarizeHttpRequestFailure("football-data.org", exception));
            }
            catch (Exception exception)
            {
                issues.Add($"football-data.org: {exception.Message}");
            }
        }

        throw new InvalidOperationException(
            "The real import did not return any data. " +
            string.Join(" ",
                issues
                    .Where(issue => !string.IsNullOrWhiteSpace(issue))
                    .Distinct(StringComparer.OrdinalIgnoreCase)));
    }

    private async Task<ExternalImportPayload> FetchFromFootballDataAsync(
        ExternalProviderOptions providerOptions,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(providerOptions.ApiToken))
        {
            throw new InvalidOperationException(
                "football-data.org token is missing. Configure ExternalProvider:ApiToken or the environment variable ExternalProvider__ApiToken.");
        }

        httpClient.BaseAddress = new Uri(providerOptions.BaseUrl);
        httpClient.DefaultRequestHeaders.Accept.Clear();
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        httpClient.DefaultRequestHeaders.Remove("X-Auth-Token");
        httpClient.DefaultRequestHeaders.Add("X-Auth-Token", providerOptions.ApiToken);

        var season = providerOptions.Season > 0 ? providerOptions.Season : DateTime.UtcNow.Year;
        var competitionCode = providerOptions.CompetitionCode.Trim().ToUpperInvariant();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(-Math.Abs(providerOptions.WindowPastDays)));
        var endDateExclusive = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(Math.Abs(providerOptions.WindowFutureDays) + 1));

        var teamsResponse = await GetJsonAsync<FootballDataCompetitionTeamsResponse>(
            $"competitions/{Uri.EscapeDataString(competitionCode)}/teams?season={season}",
            cancellationToken);

        var competitionTeams = teamsResponse?.Teams?
            .Where(team => team.Id > 0 && !string.IsNullOrWhiteSpace(team.Name))
            .ToList();

        if (competitionTeams is null || competitionTeams.Count == 0)
        {
            throw new InvalidOperationException("No teams were returned by football-data.org for the selected competition.");
        }

        var payload = new ExternalImportPayload();
        var usedShortCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var teamMappings = new Dictionary<int, TeamMapping>();

        foreach (var team in competitionTeams)
        {
            EnsureTeamMapping(teamMappings, payload, usedShortCodes, team);
        }

        var standingsResponse = await TryGetStandingsAsync(competitionCode, season, cancellationToken);
        var totalStanding = standingsResponse?.Standings?
            .FirstOrDefault(standing => string.Equals(standing.Type, "TOTAL", StringComparison.OrdinalIgnoreCase));

        foreach (var entry in totalStanding?.Table ?? [])
        {
            if (!teamMappings.TryGetValue(entry.Team.Id, out var mapping))
            {
                continue;
            }

            payload.Metrics.Add(new MetricSeed
            {
                Name = "LeaguePoints",
                Value = entry.Points,
                Unit = "points",
                Scope = MetricScope.Team,
                TeamShortCode = mapping.ShortCode,
                RecordedAtUtc = DateTime.UtcNow
            });

            payload.Metrics.Add(new MetricSeed
            {
                Name = "TablePosition",
                Value = entry.Position,
                Unit = "rank",
                Scope = MetricScope.Team,
                TeamShortCode = mapping.ShortCode,
                RecordedAtUtc = DateTime.UtcNow
            });
        }

        var matchesResponse = await GetJsonAsync<FootballDataCompetitionMatchesResponse>(
            $"competitions/{Uri.EscapeDataString(competitionCode)}/matches?season={season}&dateFrom={startDate:yyyy-MM-dd}&dateTo={endDateExclusive:yyyy-MM-dd}",
            cancellationToken);

        var matches = matchesResponse?.Matches?
            .Where(match => match.HomeTeam is not null &&
                            match.AwayTeam is not null)
            .OrderByDescending(match => ParseUtcDate(match.UtcDate))
            .Take(Math.Max(providerOptions.MaxMatches, 1))
            .ToList() ?? [];

        var uniqueMatches = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var match in matches)
        {
            var homeTeam = EnsureTeamMapping(teamMappings, payload, usedShortCodes, match.HomeTeam!);
            var awayTeam = EnsureTeamMapping(teamMappings, payload, usedShortCodes, match.AwayTeam!);
            var matchDateUtc = ParseUtcDate(match.UtcDate);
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
                Competition = match.Competition?.Name ?? competitionCode,
                Venue = match.Venue ?? "Unknown venue",
                HomeScore = match.Score?.FullTime?.Home ?? 0,
                AwayScore = match.Score?.FullTime?.Away ?? 0
            });
        }

        return payload;
    }

    private async Task<ExternalImportPayload> FetchFromSofaScoreAndGoogleAsync(
        ExternalProviderOptions providerOptions,
        CancellationToken cancellationToken)
    {
        ConfigureDefaultBrowserHeaders();

        var payload = new ExternalImportPayload();
        var usedShortCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var tournamentId = providerOptions.SofaScoreUniqueTournamentId
            ?? await ResolveSofaScoreTournamentIdAsync(providerOptions, cancellationToken);

        var startDate = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(-Math.Abs(providerOptions.WindowPastDays)));
        var endDate = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(Math.Abs(providerOptions.WindowFutureDays)));
        var matchesByKey = new Dictionary<string, ScrapedMatch>(StringComparer.OrdinalIgnoreCase);
        var teamsByName = new Dictionary<string, TeamSeed>(StringComparer.OrdinalIgnoreCase);
        string? sofaUnavailableReason = null;

        for (var date = startDate; date <= endDate; date = date.AddDays(1))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (sofaUnavailableReason is null)
            {
                try
                {
                    var sofaMatches = await GetSofaScoreMatchesForDateAsync(providerOptions, tournamentId, date, cancellationToken);
                    foreach (var match in sofaMatches)
                    {
                        MergeScrapedMatch(matchesByKey, match);
                        EnsureTeamSeed(teamsByName, usedShortCodes, match.HomeTeamName, match.CountryName);
                        EnsureTeamSeed(teamsByName, usedShortCodes, match.AwayTeamName, match.CountryName);
                    }
                }
                catch (HttpRequestException exception)
                {
                    sofaUnavailableReason = SummarizeHttpRequestFailure("SofaScore", exception);
                }
            }

            if (providerOptions.UseGoogleSupplement)
            {
                var googleMatches = await TryGetGoogleMatchesForDateAsync(providerOptions, date, cancellationToken);
                foreach (var match in googleMatches)
                {
                    MergeScrapedMatch(matchesByKey, match);
                    EnsureTeamSeed(teamsByName, usedShortCodes, match.HomeTeamName, match.CountryName);
                    EnsureTeamSeed(teamsByName, usedShortCodes, match.AwayTeamName, match.CountryName);
                }
            }
        }

        payload.Teams.AddRange(teamsByName.Values.OrderBy(team => team.Name, StringComparer.OrdinalIgnoreCase));

        foreach (var match in matchesByKey.Values.OrderBy(match => match.MatchDateUtc))
        {
            if (!teamsByName.TryGetValue(match.HomeTeamName, out var homeTeam) ||
                !teamsByName.TryGetValue(match.AwayTeamName, out var awayTeam))
            {
                continue;
            }

            payload.Matches.Add(new MatchSeed
            {
                HomeTeamShortCode = homeTeam.ShortCode,
                AwayTeamShortCode = awayTeam.ShortCode,
                MatchDateUtc = match.MatchDateUtc,
                Competition = match.Competition,
                Venue = match.Venue,
                HomeScore = match.HomeScore,
                AwayScore = match.AwayScore
            });
        }

        if (!HasSeedData(payload))
        {
            var googleDetail = providerOptions.UseGoogleSupplement
                ? "Google search did not produce any parsable fixtures."
                : "Google search supplement is disabled.";

            throw new InvalidOperationException(
                $"{sofaUnavailableReason ?? "SofaScore did not return fixtures for the configured league and date window."} {googleDetail}");
        }

        payload.Metrics.Add(new MetricSeed
        {
            Name = "MatchesInWindow",
            Value = payload.Matches.Count,
            Unit = "matches",
            Scope = MetricScope.Team,
            TeamShortCode = payload.Teams.FirstOrDefault()?.ShortCode,
            RecordedAtUtc = DateTime.UtcNow
        });

        return payload;
    }

    private async Task<FootballDataStandingsResponse?> TryGetStandingsAsync(
        string competitionCode,
        int season,
        CancellationToken cancellationToken)
    {
        try
        {
            return await GetJsonAsync<FootballDataStandingsResponse>(
                $"competitions/{Uri.EscapeDataString(competitionCode)}/standings?season={season}",
                cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    private static TeamMapping EnsureTeamMapping(
        IDictionary<int, TeamMapping> mappings,
        ExternalImportPayload payload,
        ISet<string> usedShortCodes,
        FootballDataTeamReference team)
    {
        if (mappings.TryGetValue(team.Id, out var existing))
        {
            return existing;
        }

        var teamName = team.Name ?? $"Team {team.Id}";
        var shortCode = BuildShortCode(team.Tla ?? team.ShortName, teamName, usedShortCodes);
        var country = team.Area?.Name ?? "Unknown";
        var coachName = "Unknown";

        payload.Teams.Add(new TeamSeed
        {
            Name = teamName,
            ShortCode = shortCode,
            Country = country,
            CoachName = coachName,
            CrestUrl = team.Crest
        });

        var mapping = new TeamMapping(team.Id, teamName, shortCode);
        mappings[team.Id] = mapping;
        return mapping;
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

    private static DateTime ParseUtcDate(string? utcDate)
    {
        return DateTime.TryParse(
            utcDate,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
            out var parsed)
            ? parsed
            : DateTime.UtcNow;
    }

    private void ConfigureDefaultBrowserHeaders()
    {
        httpClient.DefaultRequestHeaders.Accept.Clear();
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        httpClient.DefaultRequestHeaders.Remove("User-Agent");
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/136.0.0.0 Safari/537.36");
        httpClient.DefaultRequestHeaders.Remove("Accept-Language");
        httpClient.DefaultRequestHeaders.Add("Accept-Language", "en-US,en;q=0.9,pt-BR;q=0.8,pt;q=0.7");
    }

    private async Task<int> ResolveSofaScoreTournamentIdAsync(
        ExternalProviderOptions providerOptions,
        CancellationToken cancellationToken)
    {
        var response = await GetJsonAsync<SofaScoreUniqueTournamentsResponse>(
            $"{providerOptions.SofaScoreBaseUrl.TrimEnd('/')}/config/unique-tournaments/{providerOptions.Locale}/{providerOptions.Sport}",
            cancellationToken);

        var normalizedLeague = NormalizeKey(providerOptions.LeagueName);

        var tournament = response?.UniqueTournaments?
            .FirstOrDefault(item =>
                NormalizeKey(item.Name).Equals(normalizedLeague, StringComparison.OrdinalIgnoreCase) ||
                NormalizeKey(item.Name).Contains(normalizedLeague, StringComparison.OrdinalIgnoreCase) ||
                normalizedLeague.Contains(NormalizeKey(item.Name), StringComparison.OrdinalIgnoreCase));

        if (tournament is null)
        {
            throw new InvalidOperationException($"Could not resolve SofaScore tournament id for league '{providerOptions.LeagueName}'.");
        }

        return tournament.Id;
    }

    private async Task<List<ScrapedMatch>> GetSofaScoreMatchesForDateAsync(
        ExternalProviderOptions providerOptions,
        int tournamentId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var response = await GetJsonAsync<SofaScoreScheduledEventsResponse>(
            $"{providerOptions.SofaScoreBaseUrl.TrimEnd('/')}/sport/{providerOptions.Sport}/scheduled-events/{date:yyyy-MM-dd}",
            cancellationToken);

        return response?.Events?
            .Where(match =>
                match.HomeTeam is not null &&
                match.AwayTeam is not null &&
                match.Tournament?.UniqueTournament is not null &&
                match.Tournament.UniqueTournament.Id == tournamentId)
            .Select(match => new ScrapedMatch
            {
                Source = "SofaScore",
                HomeTeamName = match.HomeTeam!.Name ?? "Unknown home team",
                AwayTeamName = match.AwayTeam!.Name ?? "Unknown away team",
                MatchDateUtc = DateTimeOffset.FromUnixTimeSeconds(match.StartTimestamp).UtcDateTime,
                Competition = match.Tournament?.UniqueTournament?.Name ?? providerOptions.LeagueName,
                Venue = "SofaScore schedule",
                HomeScore = match.HomeScore?.Current ?? 0,
                AwayScore = match.AwayScore?.Current ?? 0,
                CountryName = match.Tournament?.Category?.Name ?? "Unknown"
            })
            .ToList() ?? [];
    }

    private async Task<List<ScrapedMatch>> TryGetGoogleMatchesForDateAsync(
        ExternalProviderOptions providerOptions,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        try
        {
            var query = Uri.EscapeDataString($"{providerOptions.LeagueName} fixtures {date:yyyy-MM-dd}");
            var html = await httpClient.GetStringAsync(
                $"{providerOptions.GoogleSearchBaseUrl}?hl=en&q={query}",
                cancellationToken);

            var document = new HtmlDocument();
            document.LoadHtml(html);

            var candidates = new List<string>();
            foreach (var node in document.DocumentNode.SelectNodes("//h3|//div|//span") ?? Enumerable.Empty<HtmlNode>())
            {
                var text = HtmlEntity.DeEntitize(node.InnerText).Trim();
                if (!string.IsNullOrWhiteSpace(text) && text.Length is > 5 and < 180)
                {
                    candidates.Add(text);
                }
            }

            var matches = new List<ScrapedMatch>();
            foreach (var candidate in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var parsed = TryParseGoogleMatchCandidate(candidate, providerOptions.LeagueName, date);
                if (parsed is not null)
                {
                    matches.Add(parsed);
                }
            }

            return matches;
        }
        catch
        {
            return [];
        }
    }

    private static ScrapedMatch? TryParseGoogleMatchCandidate(string candidate, string leagueName, DateOnly date)
    {
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return null;
        }

        var normalizedCandidate = NormalizeKey(candidate);
        if (normalizedCandidate.Contains("google", StringComparison.OrdinalIgnoreCase) ||
            normalizedCandidate.Contains("search", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var scorePattern = new Regex(
            @"^(?<home>[A-Za-zÀ-ÿ0-9\.\-' ]{2,50})\s+(?<homeScore>\d{1,2})\s*[-x:]\s*(?<awayScore>\d{1,2})\s+(?<away>[A-Za-zÀ-ÿ0-9\.\-' ]{2,50})$",
            RegexOptions.Compiled);
        var versusPattern = new Regex(
            @"^(?<home>[A-Za-zÀ-ÿ0-9\.\-' ]{2,50})\s+(vs|v)\s+(?<away>[A-Za-zÀ-ÿ0-9\.\-' ]{2,50})$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        var scoreMatch = scorePattern.Match(candidate);
        if (scoreMatch.Success)
        {
            return new ScrapedMatch
            {
                Source = "Google",
                HomeTeamName = scoreMatch.Groups["home"].Value.Trim(),
                AwayTeamName = scoreMatch.Groups["away"].Value.Trim(),
                MatchDateUtc = DateTime.SpecifyKind(date.ToDateTime(new TimeOnly(12, 0)), DateTimeKind.Utc),
                Competition = leagueName,
                Venue = "Google search",
                HomeScore = int.Parse(scoreMatch.Groups["homeScore"].Value, CultureInfo.InvariantCulture),
                AwayScore = int.Parse(scoreMatch.Groups["awayScore"].Value, CultureInfo.InvariantCulture),
                CountryName = "Unknown"
            };
        }

        var versusMatch = versusPattern.Match(candidate);
        if (versusMatch.Success)
        {
            return new ScrapedMatch
            {
                Source = "Google",
                HomeTeamName = versusMatch.Groups["home"].Value.Trim(),
                AwayTeamName = versusMatch.Groups["away"].Value.Trim(),
                MatchDateUtc = DateTime.SpecifyKind(date.ToDateTime(new TimeOnly(12, 0)), DateTimeKind.Utc),
                Competition = leagueName,
                Venue = "Google search",
                CountryName = "Unknown"
            };
        }

        return null;
    }

    private static void MergeScrapedMatch(IDictionary<string, ScrapedMatch> matchesByKey, ScrapedMatch match)
    {
        var key = $"{NormalizeKey(match.HomeTeamName)}|{NormalizeKey(match.AwayTeamName)}|{match.MatchDateUtc:yyyy-MM-dd}";
        if (!matchesByKey.TryGetValue(key, out var existing))
        {
            matchesByKey[key] = match;
            return;
        }

        if (string.Equals(existing.Source, "SofaScore", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (string.Equals(match.Source, "SofaScore", StringComparison.OrdinalIgnoreCase))
        {
            matchesByKey[key] = match;
        }
    }

    private static void EnsureTeamSeed(
        IDictionary<string, TeamSeed> teamsByName,
        ISet<string> usedShortCodes,
        string teamName,
        string countryName)
    {
        if (teamsByName.ContainsKey(teamName))
        {
            return;
        }

        teamsByName[teamName] = new TeamSeed
        {
            Name = teamName,
            ShortCode = BuildShortCode(null, teamName, usedShortCodes),
            Country = countryName,
            CoachName = "Unknown"
        };
    }

    private static string NormalizeKey(string? value)
    {
        return string.Join(
            ' ',
            (value ?? string.Empty)
                .Trim()
                .ToLowerInvariant()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private async Task<T?> GetJsonAsync<T>(string requestUri, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(requestUri, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var detail = ExtractRemoteErrorDetail(responseBody);
            var message = string.IsNullOrWhiteSpace(detail)
                ? $"{requestUri} returned HTTP {(int)response.StatusCode} ({response.StatusCode})."
                : $"{requestUri} returned HTTP {(int)response.StatusCode} ({response.StatusCode}): {detail}";

            throw new HttpRequestException(message, null, response.StatusCode);
        }

        if (string.IsNullOrWhiteSpace(responseBody))
        {
            return default;
        }

        return JsonSerializer.Deserialize<T>(responseBody);
    }

    private static string ExtractRemoteErrorDetail(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
        {
            return string.Empty;
        }

        try
        {
            using var document = JsonDocument.Parse(responseBody);
            if (document.RootElement.TryGetProperty("message", out var messageElement) &&
                messageElement.ValueKind == JsonValueKind.String)
            {
                return messageElement.GetString() ?? string.Empty;
            }

            if (document.RootElement.TryGetProperty("detail", out var detailElement) &&
                detailElement.ValueKind == JsonValueKind.String)
            {
                return detailElement.GetString() ?? string.Empty;
            }

            if (document.RootElement.TryGetProperty("error", out var errorElement))
            {
                if (errorElement.ValueKind == JsonValueKind.String)
                {
                    return errorElement.GetString() ?? string.Empty;
                }

                if (errorElement.ValueKind == JsonValueKind.Object &&
                    errorElement.TryGetProperty("reason", out var reasonElement) &&
                    reasonElement.ValueKind == JsonValueKind.String)
                {
                    return reasonElement.GetString() ?? string.Empty;
                }
            }
        }
        catch (JsonException)
        {
        }

        return responseBody.Length <= 240 ? responseBody : $"{responseBody[..240]}...";
    }

    private static bool HasSeedData(ExternalImportPayload payload)
        => payload.Teams.Count > 0 || payload.Players.Count > 0 || payload.Matches.Count > 0;

    private static void EnsurePayloadHasData(ExternalImportPayload payload, string providerName)
    {
        if (!HasSeedData(payload))
        {
            throw new InvalidOperationException(
                $"Provider '{providerName}' returned no importable data. Check the external API configuration or use the sample import.");
        }
    }

    private static string SummarizeHttpRequestFailure(string providerName, HttpRequestException exception)
    {
        if (!string.IsNullOrWhiteSpace(exception.Message))
        {
            return $"{providerName}: {exception.Message}";
        }

        return exception.StatusCode is HttpStatusCode statusCode
            ? $"{providerName}: HTTP {(int)statusCode} ({statusCode})."
            : $"{providerName}: request failed.";
    }

    private sealed record TeamMapping(int TeamId, string TeamName, string ShortCode);

    private sealed class FootballDataCompetitionTeamsResponse
    {
        [JsonPropertyName("teams")]
        public List<FootballDataTeamReference>? Teams { get; set; }
    }

    private sealed class FootballDataTeamReference
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("shortName")]
        public string? ShortName { get; set; }

        [JsonPropertyName("tla")]
        public string? Tla { get; set; }

        [JsonPropertyName("crest")]
        public string? Crest { get; set; }

        [JsonPropertyName("area")]
        public FootballDataArea? Area { get; set; }
    }

    private sealed class FootballDataArea
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }

    private sealed class FootballDataCompetitionMatchesResponse
    {
        [JsonPropertyName("matches")]
        public List<FootballDataMatch>? Matches { get; set; }
    }

    private sealed class FootballDataMatch
    {
        [JsonPropertyName("utcDate")]
        public string? UtcDate { get; set; }

        [JsonPropertyName("homeTeam")]
        public FootballDataTeamReference? HomeTeam { get; set; }

        [JsonPropertyName("awayTeam")]
        public FootballDataTeamReference? AwayTeam { get; set; }

        [JsonPropertyName("competition")]
        public FootballDataCompetition? Competition { get; set; }

        [JsonPropertyName("venue")]
        public string? Venue { get; set; }

        [JsonPropertyName("score")]
        public FootballDataScore? Score { get; set; }
    }

    private sealed class FootballDataCompetition
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }

    private sealed class FootballDataScore
    {
        [JsonPropertyName("fullTime")]
        public FootballDataScoreResult? FullTime { get; set; }
    }

    private sealed class FootballDataScoreResult
    {
        [JsonPropertyName("home")]
        public int? Home { get; set; }

        [JsonPropertyName("away")]
        public int? Away { get; set; }
    }

    private sealed class FootballDataStandingsResponse
    {
        [JsonPropertyName("standings")]
        public List<FootballDataStanding>? Standings { get; set; }
    }

    private sealed class FootballDataStanding
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("table")]
        public List<FootballDataStandingRow>? Table { get; set; }
    }

    private sealed class FootballDataStandingRow
    {
        [JsonPropertyName("position")]
        public int Position { get; set; }

        [JsonPropertyName("points")]
        public int Points { get; set; }

        [JsonPropertyName("team")]
        public FootballDataTeamReference Team { get; set; } = new();
    }

    private sealed class SofaScoreUniqueTournamentsResponse
    {
        [JsonPropertyName("uniqueTournaments")]
        public List<SofaScoreUniqueTournament>? UniqueTournaments { get; set; }
    }

    private sealed class SofaScoreScheduledEventsResponse
    {
        [JsonPropertyName("events")]
        public List<SofaScoreEvent>? Events { get; set; }
    }

    private sealed class SofaScoreEvent
    {
        [JsonPropertyName("tournament")]
        public SofaScoreTournament? Tournament { get; set; }

        [JsonPropertyName("homeTeam")]
        public SofaScoreEventTeam? HomeTeam { get; set; }

        [JsonPropertyName("awayTeam")]
        public SofaScoreEventTeam? AwayTeam { get; set; }

        [JsonPropertyName("homeScore")]
        public SofaScoreEventScore? HomeScore { get; set; }

        [JsonPropertyName("awayScore")]
        public SofaScoreEventScore? AwayScore { get; set; }

        [JsonPropertyName("startTimestamp")]
        public long StartTimestamp { get; set; }
    }

    private sealed class SofaScoreTournament
    {
        [JsonPropertyName("category")]
        public SofaScoreCategory? Category { get; set; }

        [JsonPropertyName("uniqueTournament")]
        public SofaScoreUniqueTournament? UniqueTournament { get; set; }
    }

    private sealed class SofaScoreUniqueTournament
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }

    private sealed class SofaScoreCategory
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }

    private sealed class SofaScoreEventTeam
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }

    private sealed class SofaScoreEventScore
    {
        [JsonPropertyName("current")]
        public int? Current { get; set; }
    }

    private sealed class ScrapedMatch
    {
        public string Source { get; set; } = string.Empty;
        public string HomeTeamName { get; set; } = string.Empty;
        public string AwayTeamName { get; set; } = string.Empty;
        public DateTime MatchDateUtc { get; set; }
        public string Competition { get; set; } = string.Empty;
        public string Venue { get; set; } = string.Empty;
        public int HomeScore { get; set; }
        public int AwayScore { get; set; }
        public string CountryName { get; set; } = "Unknown";
    }
}
