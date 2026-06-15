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
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SportingData.Application.Abstractions;
using SportingData.Application.Common;
using SportingData.Application.Models;
using SportingData.Domain.Entities;
using SportingData.Domain.Enums;
using SportingData.Infrastructure.Persistence;

namespace SportingData.Infrastructure.Services;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "sportingdata-api";
    public string Audience { get; set; } = "sportingdata-client";
    public string SecretKey { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 120;
}

public sealed class ExternalProviderOptions
{
    public const string SectionName = "ExternalProvider";
    public bool FallbackToSampleDataOnError { get; set; } = false;
    public string Provider { get; set; } = "FootballData";
    public string BaseUrl { get; set; } = "https://api.football-data.org/v4/";
    public string ApiToken { get; set; } = string.Empty;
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
    public int CacheDurationMinutes { get; set; } = 60;
    public decimal MinimumRequestIntervalSeconds { get; set; } = 7;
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
    IOptions<ExternalProviderOptions> options,
    SportingDataDbContext dbContext) : IExternalSportsDataService
{
    private static readonly SemaphoreSlim FetchLock = new(1, 1);
    private static readonly SemaphoreSlim RequestGate = new(1, 1);
    private static DateTime lastExternalRequestAtUtc = DateTime.MinValue;

    public async Task<ExternalImportPayload> FetchAsync(
        bool useSampleData,
        CancellationToken cancellationToken = default,
        string? competitionCode = null,
        int? season = null)
    {
        var providerOptions = options.Value;
        if (useSampleData)
        {
            return BuildSamplePayload();
        }

        if (string.IsNullOrWhiteSpace(competitionCode) || season is null)
        {
            throw new BadRequestException(
                "CompetitionCode and Season are required for a real import.");
        }

        var selectedCompetitionCode = ImportCompetitionCatalog.ValidateCode(competitionCode);
        var selectedSeason = ImportCompetitionCatalog.ValidateSeason(
            selectedCompetitionCode,
            season.Value);

        if (!string.Equals(providerOptions.Provider, "FootballData", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(providerOptions.Provider, "football-data.org", StringComparison.OrdinalIgnoreCase))
        {
            throw new ExternalProviderException(
                "The selectable competition catalog is supported only by the FootballData provider.");
        }

        await FetchLock.WaitAsync(cancellationToken);
        try
        {
            var cacheKey = BuildCacheKey(providerOptions, selectedCompetitionCode, selectedSeason);
            var cachedPayload = await TryGetCachedPayloadAsync(cacheKey, cancellationToken);
            if (cachedPayload is not null)
            {
                cachedPayload.CompetitionCode = selectedCompetitionCode;
                cachedPayload.Season = selectedSeason;
                return cachedPayload;
            }

            var payload = await FetchFromFootballDataAsync(
                providerOptions,
                selectedCompetitionCode,
                selectedSeason,
                cancellationToken);

            EnsurePayloadHasData(payload, providerOptions.Provider);
            payload.CompetitionCode = selectedCompetitionCode;
            payload.Season = selectedSeason;
            await SaveCachedPayloadAsync(cacheKey, providerOptions, payload, cancellationToken);
            return payload;
        }
        catch (HttpRequestException exception)
        {
            if (providerOptions.FallbackToSampleDataOnError)
            {
                return BuildSamplePayload();
            }

            throw new ExternalProviderException(
                SummarizeHttpRequestFailure(providerOptions.Provider, exception));
        }
        catch (JsonException exception)
        {
            if (providerOptions.FallbackToSampleDataOnError)
            {
                return BuildSamplePayload();
            }

            throw new ExternalProviderException(
                $"Provider '{providerOptions.Provider}' returned an incompatible JSON response: {exception.Message}");
        }
        catch
        {
            if (providerOptions.FallbackToSampleDataOnError)
            {
                return BuildSamplePayload();
            }

            throw;
        }
        finally
        {
            FetchLock.Release();
        }
    }

    public async Task<TournamentDataResponse> GetTournamentAsync(
        string competitionCode,
        int season,
        CancellationToken cancellationToken = default)
    {
        var providerOptions = options.Value;
        var selectedCompetitionCode = ImportCompetitionCatalog.ValidateCode(competitionCode);
        if (selectedCompetitionCode is not ("WC" or "CL"))
        {
            throw new BadRequestException(
                "The simulator currently supports only WC and CL.");
        }

        var selectedSeason = ImportCompetitionCatalog.ValidateSeason(
            selectedCompetitionCode,
            season);

        if (!string.Equals(providerOptions.Provider, "FootballData", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(providerOptions.Provider, "football-data.org", StringComparison.OrdinalIgnoreCase))
        {
            throw new ExternalProviderException(
                "The tournament simulator is supported only by the FootballData provider.");
        }

        await FetchLock.WaitAsync(cancellationToken);
        try
        {
            var cacheKey = BuildTournamentCacheKey(
                providerOptions,
                selectedCompetitionCode,
                selectedSeason);
            var cachedTournament = await TryGetCachedTournamentAsync(cacheKey, cancellationToken);
            if (cachedTournament is not null)
            {
                return cachedTournament;
            }

            var tournament = await FetchTournamentFromFootballDataAsync(
                providerOptions,
                selectedCompetitionCode,
                selectedSeason,
                cancellationToken);

            await SaveCachedTournamentAsync(
                cacheKey,
                providerOptions,
                tournament,
                cancellationToken);
            return tournament;
        }
        catch (HttpRequestException exception)
        {
            throw new ExternalProviderException(
                SummarizeHttpRequestFailure(providerOptions.Provider, exception));
        }
        catch (JsonException exception)
        {
            throw new ExternalProviderException(
                $"Provider '{providerOptions.Provider}' returned incompatible tournament data: {exception.Message}");
        }
        finally
        {
            FetchLock.Release();
        }
    }

    private async Task<TournamentDataResponse> FetchTournamentFromFootballDataAsync(
        ExternalProviderOptions providerOptions,
        string competitionCode,
        int season,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(providerOptions.ApiToken))
        {
            throw new ExternalProviderException(
                "football-data.org token is missing. Configure ExternalProvider:ApiToken or the environment variable ExternalProvider__ApiToken.");
        }

        if (!Uri.TryCreate(
                $"{providerOptions.BaseUrl.Trim().TrimEnd('/')}/",
                UriKind.Absolute,
                out var providerBaseUri))
        {
            throw new ExternalProviderException(
                "football-data.org base URL is invalid. Check ExternalProvider:BaseUrl.");
        }

        httpClient.DefaultRequestHeaders.Accept.Clear();
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        httpClient.DefaultRequestHeaders.Remove("X-Auth-Token");
        httpClient.DefaultRequestHeaders.Add("X-Auth-Token", providerOptions.ApiToken);

        var matchesResponse = await GetJsonAsync<FootballDataCompetitionMatchesResponse>(
            new Uri(
                providerBaseUri,
                $"competitions/{Uri.EscapeDataString(competitionCode)}/matches?season={season}").AbsoluteUri,
            cancellationToken);
        var matches = matchesResponse?.Matches ?? [];

        if (matches.Count == 0)
        {
            throw new ExternalProviderException(
                "football-data.org returned no matches for the selected tournament.");
        }

        var standingsResponse = await TryGetStandingsAsync(
            providerBaseUri,
            competitionCode,
            season,
            cancellationToken);
        var totalStanding = standingsResponse?.Standings?
            .FirstOrDefault(standing =>
                string.Equals(standing.Type, "TOTAL", StringComparison.OrdinalIgnoreCase));
        var teamsById = new Dictionary<int, TournamentTeamResponse>();

        foreach (var match in matches)
        {
            AddTournamentTeam(teamsById, match.HomeTeam);
            AddTournamentTeam(teamsById, match.AwayTeam);
        }

        foreach (var row in totalStanding?.Table ?? [])
        {
            AddTournamentTeam(teamsById, row.Team);
        }

        var response = new TournamentDataResponse
        {
            CompetitionCode = competitionCode,
            Season = season,
            Format = competitionCode == "WC"
                ? "WORLD_CUP_2026"
                : "CHAMPIONS_LEAGUE_KNOCKOUT",
            FromCache = false,
            SourceFetchedAtUtc = DateTime.UtcNow,
            Teams = teamsById.Values
                .OrderBy(team => team.Name, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            Matches = matches
                .OrderBy(match => ParseNullableUtcDate(match.UtcDate))
                .Select(MapTournamentMatch)
                .ToList(),
            Standings = (totalStanding?.Table ?? [])
                .Where(row => row.Team.Id is > 0 && !string.IsNullOrWhiteSpace(row.Team.Name))
                .OrderBy(row => row.Position)
                .Select(row => new TournamentStandingResponse
                {
                    Position = row.Position,
                    TeamId = row.Team.Id!.Value,
                    TeamName = row.Team.Name!.Trim(),
                    TeamTla = (row.Team.Tla ?? row.Team.ShortName ?? string.Empty).Trim(),
                    PlayedGames = row.PlayedGames,
                    Won = row.Won,
                    Draw = row.Draw,
                    Lost = row.Lost,
                    Points = row.Points,
                    GoalsFor = row.GoalsFor,
                    GoalsAgainst = row.GoalsAgainst,
                    GoalDifference = row.GoalDifference
                })
                .ToList()
        };

        AssignTournamentDisplayCodes(response.Teams);

        if (competitionCode == "WC")
        {
            response.ThirdPlaceTargetGroups = ["A", "B", "D", "E", "G", "I", "K", "L"];
            response.ThirdPlaceAssignments = new Dictionary<string, string>(
                WorldCupThirdPlaceMatrix.GetAll(),
                StringComparer.Ordinal);
        }

        return response;
    }

    private static void AddTournamentTeam(
        IDictionary<int, TournamentTeamResponse> teamsById,
        FootballDataTeamReference? team)
    {
        if (!IsResolvedTeam(team) || teamsById.ContainsKey(team!.Id!.Value))
        {
            return;
        }

        teamsById[team.Id.Value] = new TournamentTeamResponse
        {
            ProviderId = team.Id.Value,
            Name = team.Name!.Trim(),
            ShortName = (team.ShortName ?? team.Name).Trim(),
            Tla = (team.Tla ?? team.ShortName ?? team.Name).Trim(),
            CrestUrl = team.Crest
        };
    }

    private static TournamentMatchResponse MapTournamentMatch(FootballDataMatch match)
        => new()
        {
            ProviderId = match.Id,
            UtcDate = ParseNullableUtcDate(match.UtcDate),
            Status = match.Status ?? string.Empty,
            Stage = match.Stage ?? string.Empty,
            Group = match.Group,
            Matchday = match.Matchday,
            HomeTeamId = match.HomeTeam?.Id,
            HomeTeamName = match.HomeTeam?.Name,
            HomeTeamTla = match.HomeTeam?.Tla ?? match.HomeTeam?.ShortName,
            AwayTeamId = match.AwayTeam?.Id,
            AwayTeamName = match.AwayTeam?.Name,
            AwayTeamTla = match.AwayTeam?.Tla ?? match.AwayTeam?.ShortName,
            HomeScore = match.Score?.FullTime?.Home,
            AwayScore = match.Score?.FullTime?.Away,
            Winner = match.Score?.Winner
        };

    private async Task<ExternalImportPayload> FetchFromSofaScoreGoogleWithFallbackAsync(
        ExternalProviderOptions providerOptions,
        string competitionCode,
        int season,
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
                var payload = await FetchFromFootballDataAsync(
                    providerOptions,
                    competitionCode,
                    season,
                    cancellationToken);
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

        throw new ExternalProviderException(
            "The real import did not return any data. " +
            string.Join(" ",
                issues
                    .Where(issue => !string.IsNullOrWhiteSpace(issue))
                    .Distinct(StringComparer.OrdinalIgnoreCase)));
    }

    private async Task<ExternalImportPayload> FetchFromFootballDataAsync(
        ExternalProviderOptions providerOptions,
        string competitionCode,
        int season,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(providerOptions.ApiToken))
        {
            throw new ExternalProviderException(
                "football-data.org token is missing. Configure ExternalProvider:ApiToken or the environment variable ExternalProvider__ApiToken.");
        }

        if (!Uri.TryCreate(
                $"{providerOptions.BaseUrl.Trim().TrimEnd('/')}/",
                UriKind.Absolute,
                out var providerBaseUri))
        {
            throw new ExternalProviderException(
                "football-data.org base URL is invalid. Check ExternalProvider:BaseUrl.");
        }

        httpClient.DefaultRequestHeaders.Accept.Clear();
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        httpClient.DefaultRequestHeaders.Remove("X-Auth-Token");
        httpClient.DefaultRequestHeaders.Add("X-Auth-Token", providerOptions.ApiToken);

        var startDate = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(-Math.Abs(providerOptions.WindowPastDays)));
        var endDateExclusive = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(Math.Abs(providerOptions.WindowFutureDays) + 1));

        var teamsResponse = await GetJsonAsync<FootballDataCompetitionTeamsResponse>(
            new Uri(
                providerBaseUri,
                $"competitions/{Uri.EscapeDataString(competitionCode)}/teams?season={season}").AbsoluteUri,
            cancellationToken);

        var competitionTeams = teamsResponse?.Teams?
            .Where(IsResolvedTeam)
            .ToList();

        if (competitionTeams is null || competitionTeams.Count == 0)
        {
            throw new ExternalProviderException("No teams were returned by football-data.org for the selected competition.");
        }

        var payload = new ExternalImportPayload();
        var usedShortCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var teamMappings = new Dictionary<int, TeamMapping>();

        foreach (var team in competitionTeams)
        {
            EnsureTeamMapping(teamMappings, payload, usedShortCodes, team);
        }

        var standingsResponse = await TryGetStandingsAsync(
            providerBaseUri,
            competitionCode,
            season,
            cancellationToken);
        var totalStanding = standingsResponse?.Standings?
            .FirstOrDefault(standing => string.Equals(standing.Type, "TOTAL", StringComparison.OrdinalIgnoreCase));

        foreach (var entry in totalStanding?.Table ?? [])
        {
            if (entry.Team.Id is not int teamId ||
                !teamMappings.TryGetValue(teamId, out var mapping))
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
            new Uri(
                providerBaseUri,
                $"competitions/{Uri.EscapeDataString(competitionCode)}/matches?season={season}&dateFrom={startDate:yyyy-MM-dd}&dateTo={endDateExclusive:yyyy-MM-dd}").AbsoluteUri,
            cancellationToken);

        var matches = matchesResponse?.Matches?
            .Where(match => IsResolvedTeam(match.HomeTeam) &&
                            IsResolvedTeam(match.AwayTeam))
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
                HomeScore = match.Score?.FullTime?.Home,
                AwayScore = match.Score?.FullTime?.Away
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

            throw new ExternalProviderException(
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
        Uri providerBaseUri,
        string competitionCode,
        int season,
        CancellationToken cancellationToken)
    {
        try
        {
            return await GetJsonAsync<FootballDataStandingsResponse>(
                new Uri(
                    providerBaseUri,
                    $"competitions/{Uri.EscapeDataString(competitionCode)}/standings?season={season}").AbsoluteUri,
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
        if (team.Id is not int teamId ||
            teamId <= 0 ||
            string.IsNullOrWhiteSpace(team.Name))
        {
            throw new ExternalProviderException(
                "football-data.org returned a match with an unresolved team.");
        }

        if (mappings.TryGetValue(teamId, out var existing))
        {
            return existing;
        }

        var teamName = team.Name.Trim();
        var shortCode = BuildShortCode(team.Tla ?? team.ShortName, teamName, usedShortCodes);
        var country = team.Area?.Name ?? "Unknown";
        var coachName = team.Coach?.Name;
        if (string.IsNullOrWhiteSpace(coachName))
        {
            coachName = team.Staff?
                .FirstOrDefault(person =>
                    person.Position?.Contains("coach", StringComparison.OrdinalIgnoreCase) == true ||
                    person.Position?.Contains("manager", StringComparison.OrdinalIgnoreCase) == true)
                ?.Name;
        }

        payload.Teams.Add(new TeamSeed
        {
            Name = teamName,
            ShortCode = shortCode,
            Country = country,
            CoachName = string.IsNullOrWhiteSpace(coachName) ? "Unknown" : coachName.Trim(),
            CrestUrl = team.Crest
        });

        foreach (var player in team.Squad ?? [])
        {
            if (string.IsNullOrWhiteSpace(player.Name) ||
                !DateOnly.TryParse(player.DateOfBirth, CultureInfo.InvariantCulture, DateTimeStyles.None, out var birthDate))
            {
                continue;
            }

            var alreadyIncluded = payload.Players.Any(existingPlayer =>
                string.Equals(existingPlayer.FullName, player.Name, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(existingPlayer.TeamShortCode, shortCode, StringComparison.OrdinalIgnoreCase));

            if (alreadyIncluded)
            {
                continue;
            }

            payload.Players.Add(new PlayerSeed
            {
                FullName = player.Name.Trim(),
                Position = string.IsNullOrWhiteSpace(player.Position) ? "Unknown" : player.Position.Trim(),
                ShirtNumber = player.ShirtNumber ?? 0,
                BirthDate = birthDate,
                TeamShortCode = shortCode
            });
        }

        var mapping = new TeamMapping(teamId, teamName, shortCode);
        mappings[teamId] = mapping;
        return mapping;
    }

    private static bool IsResolvedTeam(FootballDataTeamReference? team)
        => team?.Id is > 0 && !string.IsNullOrWhiteSpace(team.Name);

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
        => TeamCodeUtility.CreateUnique(providedShortCode, teamName, usedShortCodes);

    private static void AssignTournamentDisplayCodes(IReadOnlyCollection<TournamentTeamResponse> teams)
    {
        var tlaCounts = teams
            .Select(team => TeamCodeUtility.Normalize(team.Tla))
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .GroupBy(code => code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);

        var usedCodes = new HashSet<string>(
            tlaCounts.Where(entry => entry.Value == 1).Select(entry => entry.Key),
            StringComparer.OrdinalIgnoreCase);

        foreach (var team in teams)
        {
            var normalizedTla = TeamCodeUtility.Normalize(team.Tla);
            if (!string.IsNullOrWhiteSpace(normalizedTla) &&
                tlaCounts.TryGetValue(normalizedTla, out var count) &&
                count == 1)
            {
                team.DisplayCode = normalizedTla;
                continue;
            }

            team.DisplayCode = TeamCodeUtility.CreateUnique(
                null,
                string.IsNullOrWhiteSpace(team.ShortName) ? team.Name : team.ShortName,
                usedCodes);
        }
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

    private static DateTime? ParseNullableUtcDate(string? utcDate)
    {
        return DateTime.TryParse(
            utcDate,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
            out var parsed)
            ? parsed
            : null;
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
            throw new ExternalProviderException($"Could not resolve SofaScore tournament id for league '{providerOptions.LeagueName}'.");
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
                HomeScore = match.HomeScore?.Current,
                AwayScore = match.AwayScore?.Current,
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
            await WaitForRequestSlotAsync(cancellationToken);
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
        const int maxAttempts = 3;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                return await GetJsonOnceAsync<T>(requestUri, cancellationToken);
            }
            catch (HttpRequestException exception)
                when (attempt < maxAttempts && ShouldRetry(exception.StatusCode))
            {
                var delay = TimeSpan.FromMilliseconds(250 * Math.Pow(2, attempt - 1));
                await Task.Delay(delay, cancellationToken);
            }
        }

        throw new ExternalProviderException("The external request retry loop ended unexpectedly.");
    }

    private async Task<T?> GetJsonOnceAsync<T>(string requestUri, CancellationToken cancellationToken)
    {
        await WaitForRequestSlotAsync(cancellationToken);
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

    private async Task<ExternalImportPayload?> TryGetCachedPayloadAsync(
        string cacheKey,
        CancellationToken cancellationToken)
    {
        var snapshot = await dbContext.ExternalImportSnapshots
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.CacheKey == cacheKey, cancellationToken);

        if (snapshot is null || snapshot.ExpiresAtUtc <= DateTime.UtcNow)
        {
            return null;
        }

        try
        {
            var payload = JsonSerializer.Deserialize<ExternalImportPayload>(snapshot.PayloadJson);
            if (payload is null || !HasSeedData(payload))
            {
                return null;
            }

            payload.FromCache = true;
            payload.SourceFetchedAtUtc = snapshot.FetchedAtUtc;
            return payload;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task SaveCachedPayloadAsync(
        string cacheKey,
        ExternalProviderOptions providerOptions,
        ExternalImportPayload payload,
        CancellationToken cancellationToken)
    {
        if (providerOptions.CacheDurationMinutes <= 0)
        {
            return;
        }

        var fetchedAtUtc = DateTime.UtcNow;
        payload.FromCache = false;
        payload.SourceFetchedAtUtc = fetchedAtUtc;
        var snapshot = await dbContext.ExternalImportSnapshots
            .SingleOrDefaultAsync(item => item.CacheKey == cacheKey, cancellationToken);

        if (snapshot is null)
        {
            snapshot = new ExternalImportSnapshot { CacheKey = cacheKey };
            await dbContext.ExternalImportSnapshots.AddAsync(snapshot, cancellationToken);
        }

        snapshot.Provider = providerOptions.Provider.Trim();
        snapshot.PayloadJson = JsonSerializer.Serialize(payload);
        snapshot.FetchedAtUtc = fetchedAtUtc;
        snapshot.ExpiresAtUtc = fetchedAtUtc.AddMinutes(providerOptions.CacheDurationMinutes);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<TournamentDataResponse?> TryGetCachedTournamentAsync(
        string cacheKey,
        CancellationToken cancellationToken)
    {
        var snapshot = await dbContext.ExternalImportSnapshots
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.CacheKey == cacheKey, cancellationToken);

        if (snapshot is null || snapshot.ExpiresAtUtc <= DateTime.UtcNow)
        {
            return null;
        }

        try
        {
            var tournament = JsonSerializer.Deserialize<TournamentDataResponse>(snapshot.PayloadJson);
            if (tournament is null || tournament.Matches.Count == 0)
            {
                return null;
            }

            AssignTournamentDisplayCodes(tournament.Teams);
            tournament.FromCache = true;
            tournament.SourceFetchedAtUtc = snapshot.FetchedAtUtc;
            return tournament;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task SaveCachedTournamentAsync(
        string cacheKey,
        ExternalProviderOptions providerOptions,
        TournamentDataResponse tournament,
        CancellationToken cancellationToken)
    {
        var fetchedAtUtc = tournament.SourceFetchedAtUtc ?? DateTime.UtcNow;
        tournament.FromCache = false;
        tournament.SourceFetchedAtUtc = fetchedAtUtc;

        if (providerOptions.CacheDurationMinutes <= 0)
        {
            return;
        }

        var snapshot = await dbContext.ExternalImportSnapshots
            .SingleOrDefaultAsync(item => item.CacheKey == cacheKey, cancellationToken);

        if (snapshot is null)
        {
            snapshot = new ExternalImportSnapshot { CacheKey = cacheKey };
            await dbContext.ExternalImportSnapshots.AddAsync(snapshot, cancellationToken);
        }

        snapshot.Provider = providerOptions.Provider.Trim();
        snapshot.PayloadJson = JsonSerializer.Serialize(tournament);
        snapshot.FetchedAtUtc = fetchedAtUtc;
        snapshot.ExpiresAtUtc = fetchedAtUtc.AddMinutes(providerOptions.CacheDurationMinutes);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string BuildCacheKey(
        ExternalProviderOptions providerOptions,
        string competitionCode,
        int season)
    {
        return string.Join(
            '|',
            providerOptions.Provider.Trim().ToUpperInvariant(),
            providerOptions.BaseUrl.Trim().TrimEnd('/').ToUpperInvariant(),
            competitionCode,
            season,
            providerOptions.WindowPastDays,
            providerOptions.WindowFutureDays,
            providerOptions.MaxMatches,
            providerOptions.SofaScoreUniqueTournamentId,
            providerOptions.UseGoogleSupplement);
    }

    private static string BuildTournamentCacheKey(
        ExternalProviderOptions providerOptions,
        string competitionCode,
        int season)
        => string.Join(
            '|',
            "TOURNAMENT_V1",
            providerOptions.Provider.Trim().ToUpperInvariant(),
            providerOptions.BaseUrl.Trim().TrimEnd('/').ToUpperInvariant(),
            competitionCode,
            season);

    private async Task WaitForRequestSlotAsync(CancellationToken cancellationToken)
    {
        var minimumInterval = TimeSpan.FromSeconds(
            Math.Max((double)options.Value.MinimumRequestIntervalSeconds, 0));

        if (minimumInterval <= TimeSpan.Zero)
        {
            return;
        }

        await RequestGate.WaitAsync(cancellationToken);
        try
        {
            var elapsed = DateTime.UtcNow - lastExternalRequestAtUtc;
            if (elapsed < minimumInterval)
            {
                await Task.Delay(minimumInterval - elapsed, cancellationToken);
            }

            lastExternalRequestAtUtc = DateTime.UtcNow;
        }
        finally
        {
            RequestGate.Release();
        }
    }

    private static bool ShouldRetry(HttpStatusCode? statusCode)
        => statusCode is null ||
           statusCode == HttpStatusCode.TooManyRequests ||
           (int)statusCode >= 500;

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
            throw new ExternalProviderException(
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
        public int? Id { get; set; }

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

        [JsonPropertyName("coach")]
        public FootballDataPerson? Coach { get; set; }

        [JsonPropertyName("squad")]
        public List<FootballDataPerson>? Squad { get; set; }

        [JsonPropertyName("staff")]
        public List<FootballDataPerson>? Staff { get; set; }
    }

    private sealed class FootballDataPerson
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("position")]
        public string? Position { get; set; }

        [JsonPropertyName("dateOfBirth")]
        public string? DateOfBirth { get; set; }

        [JsonPropertyName("shirtNumber")]
        public int? ShirtNumber { get; set; }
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
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("utcDate")]
        public string? UtcDate { get; set; }

        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("stage")]
        public string? Stage { get; set; }

        [JsonPropertyName("group")]
        public string? Group { get; set; }

        [JsonPropertyName("matchday")]
        public int? Matchday { get; set; }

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
        [JsonPropertyName("winner")]
        public string? Winner { get; set; }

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

        [JsonPropertyName("playedGames")]
        public int PlayedGames { get; set; }

        [JsonPropertyName("won")]
        public int Won { get; set; }

        [JsonPropertyName("draw")]
        public int Draw { get; set; }

        [JsonPropertyName("lost")]
        public int Lost { get; set; }

        [JsonPropertyName("goalsFor")]
        public int GoalsFor { get; set; }

        [JsonPropertyName("goalsAgainst")]
        public int GoalsAgainst { get; set; }

        [JsonPropertyName("goalDifference")]
        public int GoalDifference { get; set; }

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
        public int? HomeScore { get; set; }
        public int? AwayScore { get; set; }
        public string CountryName { get; set; } = "Unknown";
    }
}
