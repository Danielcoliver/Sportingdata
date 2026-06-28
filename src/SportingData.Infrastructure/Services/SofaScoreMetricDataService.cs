using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SportingData.Application.Abstractions;
using SportingData.Application.Common;
using SportingData.Application.Models;
using SportingData.Domain.Enums;
using SportingData.Infrastructure.Persistence;

namespace SportingData.Infrastructure.Services;

public sealed class SofaScoreMetricDataService(
    HttpClient httpClient,
    IOptions<RapidApiOptions> options,
    SportingDataDbContext dbContext,
    ILogger<SofaScoreMetricDataService> logger) : IExternalMetricDataService
{
    private static readonly SemaphoreSlim SyncLock = new(1, 1);
    private static readonly IReadOnlyDictionary<string, MetricDefinition> PlayerMatchMetrics =
        new Dictionary<string, MetricDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            ["minutesPlayed"] = new("MinutesPlayed", "minutes"),
            ["rating"] = new("Rating", "rating"),
            ["goals"] = new("Goals", "goals"),
            ["goalAssist"] = new("Assists", "assists"),
            ["expectedGoals"] = new("ExpectedGoals", "goals"),
            ["expectedAssists"] = new("ExpectedAssists", "assists"),
            ["totalShots"] = new("TotalShots", "shots"),
            ["onTargetScoringAttempt"] = new("ShotsOnTarget", "shots"),
            ["shotsOnTarget"] = new("ShotsOnTarget", "shots"),
            ["totalPass"] = new("TotalPasses", "passes"),
            ["accuratePass"] = new("AccuratePasses", "passes"),
            ["keyPass"] = new("KeyPasses", "passes"),
            ["totalLongBalls"] = new("TotalLongBalls", "passes"),
            ["accurateLongBalls"] = new("AccurateLongBalls", "passes"),
            ["touches"] = new("Touches", "touches"),
            ["possessionLostCtrl"] = new("PossessionLost", "count"),
            ["totalContest"] = new("DribblesAttempted", "count"),
            ["wonContest"] = new("SuccessfulDribbles", "count"),
            ["totalTackle"] = new("Tackles", "count"),
            ["interceptionWon"] = new("Interceptions", "count"),
            ["totalClearance"] = new("Clearances", "count"),
            ["saves"] = new("Saves", "count"),
            ["goalsPrevented"] = new("GoalsPrevented", "goals"),
            ["fouls"] = new("FoulsCommitted", "count"),
            ["wasFouled"] = new("FoulsReceived", "count"),
            ["yellowCard"] = new("YellowCards", "cards"),
            ["redCard"] = new("RedCards", "cards")
        };

    private static readonly HashSet<string> TeamOverallMetrics =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "goalsScored", "goalsConceded", "assists", "shots", "penaltyGoals",
            "freeKickGoals", "bigChances", "bigChancesCreated", "bigChancesMissed",
            "shotsOnTarget", "successfulDribbles", "corners", "averageBallPossession",
            "totalPasses", "accuratePasses", "accuratePassesPercentage", "cleanSheets",
            "tackles", "interceptions", "saves", "errorsLeadingToGoal",
            "duelsWonPercentage", "possessionLost", "offsides", "fouls",
            "yellowCards", "redCards", "avgRating", "matches"
        };

    public async Task<ExternalMetricSyncPayload> FetchAsync(
        ExternalMetricSyncRequest request,
        CancellationToken cancellationToken = default)
    {
        var rapidApiOptions = options.Value;
        ValidateConfiguration(rapidApiOptions);

        var maxMatches = request.IncludeMatches
            ? Math.Clamp(
                request.MaxMatches,
                1,
                Math.Max(rapidApiOptions.MaxMatchesPerMetricSync, 1))
            : 0;
        var usage = new RequestUsage(Math.Max(rapidApiOptions.MaxMetricRequestsPerRun, 1));
        var baseUri = new Uri($"{rapidApiOptions.BaseUrl.Trim().TrimEnd('/')}/", UriKind.Absolute);

        await SyncLock.WaitAsync(cancellationToken);
        try
        {
            var teamId = request.SofaScoreTeamId
                ?? await ResolveTeamIdAsync(baseUri, rapidApiOptions, request, usage, cancellationToken)
                ?? throw new ExternalProviderException(
                    $"SofaScore did not resolve one unambiguous team for '{request.TeamName}'.");

            var eventsJson = await GetCachedOrFetchJsonAsync(
                $"rapidapi:sofascore:last-matches:{teamId}:0",
                new Uri(baseUri, $"teams/get-last-matches?teamId={teamId}&page=0"),
                Math.Min(Math.Max(rapidApiOptions.CacheDurationMinutes, 1), 60),
                rapidApiOptions,
                usage,
                cancellationToken);
            var events = ReadEvents(eventsJson, teamId);
            var selectedEvents = request.IncludeMatches
                ? MatchLocalEvents(
                    events,
                    request.LocalMatches,
                    request.TeamId,
                    teamId,
                    maxMatches)
                : [];
            var contextEvent = selectedEvents
                .Select(item => item.Event)
                .FirstOrDefault(item => item.TournamentId > 0 && item.SeasonId > 0)
                ?? events.FirstOrDefault(item =>
                    item.IsFinished && item.TournamentId > 0 && item.SeasonId > 0)
                ?? throw new ExternalProviderException(
                    $"SofaScore returned no finished match with tournament context for '{request.TeamName}'.");

            var payload = new ExternalMetricSyncPayload
            {
                SofaScoreTeamId = teamId,
                Competition = contextEvent.Competition,
                Season = contextEvent.Season,
                RequestBudget = usage.Budget,
                MatchesSkipped = request.IncludeMatches
                    ? Math.Max(0, maxMatches - selectedEvents.Count)
                    : 0
            };

            if (request.IncludeOverall)
            {
                var playerStatisticsJson = await GetCachedOrFetchJsonAsync(
                    $"rapidapi:sofascore:team-player-statistics:{teamId}:{contextEvent.TournamentId}:{contextEvent.SeasonId}:overall",
                    new Uri(
                        baseUri,
                        $"teams/get-player-statistics?teamId={teamId}&tournamentId={contextEvent.TournamentId}&seasonId={contextEvent.SeasonId}&type=overall"),
                    rapidApiOptions.CacheDurationMinutes,
                    rapidApiOptions,
                    usage,
                    cancellationToken);
                payload.Metrics.AddRange(ReadOverallPlayerMetrics(
                    playerStatisticsJson,
                    teamId,
                    contextEvent.StartUtc));

                var teamStatisticsJson = await GetCachedOrFetchJsonAsync(
                    $"rapidapi:sofascore:team-statistics:{teamId}:{contextEvent.TournamentId}:{contextEvent.SeasonId}:overall",
                    new Uri(
                        baseUri,
                        $"teams/get-statistics?teamId={teamId}&tournamentId={contextEvent.TournamentId}&seasonId={contextEvent.SeasonId}&type=overall"),
                    rapidApiOptions.CacheDurationMinutes,
                    rapidApiOptions,
                    usage,
                    cancellationToken);
                payload.Metrics.AddRange(ReadOverallTeamMetrics(
                    teamStatisticsJson,
                    request.TeamId,
                    contextEvent.StartUtc));
            }

            foreach (var selectedEvent in selectedEvents)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var eventItem = selectedEvent.Event;
                var lineupJson = await GetCachedOrFetchJsonAsync(
                    $"rapidapi:sofascore:match-lineups:{eventItem.Id}",
                    new Uri(baseUri, $"matches/get-lineups?matchId={eventItem.Id}"),
                    rapidApiOptions.CompletedMatchCacheDurationMinutes,
                    rapidApiOptions,
                    usage,
                    cancellationToken);
                payload.Metrics.AddRange(ReadPlayerMatchMetrics(
                    lineupJson,
                    teamId,
                    selectedEvent.LocalMatch.MatchId,
                    eventItem.StartUtc));

                var statisticsJson = await GetCachedOrFetchJsonAsync(
                    $"rapidapi:sofascore:match-statistics:{eventItem.Id}",
                    new Uri(baseUri, $"matches/get-statistics?matchId={eventItem.Id}"),
                    rapidApiOptions.CompletedMatchCacheDurationMinutes,
                    rapidApiOptions,
                    usage,
                    cancellationToken);
                payload.Metrics.AddRange(ReadTeamMatchMetrics(
                    statisticsJson,
                    selectedEvent.LocalMatch,
                    eventItem.StartUtc));
                payload.Matches.Add(new ExternalMetricMatchSeed
                {
                    MatchId = selectedEvent.LocalMatch.MatchId,
                    SofaScoreEventId = eventItem.Id,
                    SofaScoreHomeTeamId = eventItem.HomeTeamId,
                    SofaScoreAwayTeamId = eventItem.AwayTeamId
                });
            }

            payload.RequestsMade = usage.RequestsMade;
            payload.CacheHits = usage.CacheHits;
            logger.LogInformation(
                "SofaScore metric sync fetched {MetricCount} metrics for team {TeamId} using {RequestCount} requests and {CacheHitCount} cache hits.",
                payload.Metrics.Count,
                request.TeamId,
                usage.RequestsMade,
                usage.CacheHits);
            return payload;
        }
        finally
        {
            SyncLock.Release();
        }
    }

    private static void ValidateConfiguration(RapidApiOptions rapidApiOptions)
    {
        if (!rapidApiOptions.Enabled || !rapidApiOptions.MetricsEnabled)
        {
            throw new ExternalProviderException("SofaScore metric synchronization is disabled.");
        }

        if (string.IsNullOrWhiteSpace(rapidApiOptions.ApiKey))
        {
            throw new ExternalProviderException("RapidAPI key is not configured.");
        }

        if (!Uri.TryCreate(
                $"{rapidApiOptions.BaseUrl.Trim().TrimEnd('/')}/",
                UriKind.Absolute,
                out _))
        {
            throw new ExternalProviderException("RapidAPI base URL is invalid.");
        }
    }

    private async Task<long?> ResolveTeamIdAsync(
        Uri baseUri,
        RapidApiOptions rapidApiOptions,
        ExternalMetricSyncRequest request,
        RequestUsage usage,
        CancellationToken cancellationToken)
    {
        var normalizedTeamName = SofaScoreTeamNameMatcher.NormalizeName(request.TeamName);
        var json = await GetCachedOrFetchJsonAsync(
            $"rapidapi:sofascore:team-search:{SofaScoreTeamNameMatcher.NormalizeCacheKey(request.TeamName)}",
            new Uri(
                baseUri,
                $"search?q={Uri.EscapeDataString(request.TeamName.Trim())}&type=all&page=0"),
            rapidApiOptions.CacheDurationMinutes,
            rapidApiOptions,
            usage,
            cancellationToken);

        using var document = JsonDocument.Parse(json);
        var candidates = ReadTeamCandidates(document.RootElement)
            .Where(candidate =>
                candidate.Id > 0 &&
                SofaScoreTeamNameMatcher.IsMatch(candidate.Name, normalizedTeamName) &&
                (string.IsNullOrWhiteSpace(candidate.Gender) ||
                 string.Equals(candidate.Gender, "M", StringComparison.OrdinalIgnoreCase)) &&
                (string.IsNullOrWhiteSpace(candidate.Sport) ||
                 candidate.Sport.Contains("football", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        if (candidates.Count > 1 && !string.IsNullOrWhiteSpace(request.TeamCountry))
        {
            var country = NormalizeText(request.TeamCountry);
            var countryMatches = candidates
                .Where(candidate =>
                    string.Equals(NormalizeText(candidate.Country), country, StringComparison.Ordinal))
                .ToList();
            if (countryMatches.Count > 0)
            {
                candidates = countryMatches;
            }
        }

        return candidates.Count == 1 ? candidates[0].Id : null;
    }

    private async Task<string> GetCachedOrFetchJsonAsync(
        string cacheKey,
        Uri requestUri,
        int cacheDurationMinutes,
        RapidApiOptions rapidApiOptions,
        RequestUsage usage,
        CancellationToken cancellationToken)
    {
        var cachedJson = await dbContext.ExternalImportSnapshots
            .AsNoTracking()
            .Where(snapshot =>
                snapshot.CacheKey == cacheKey &&
                snapshot.ExpiresAtUtc > DateTime.UtcNow)
            .Select(snapshot => snapshot.PayloadJson)
            .SingleOrDefaultAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(cachedJson))
        {
            using var _ = JsonDocument.Parse(cachedJson);
            usage.CacheHits++;
            return cachedJson;
        }

        if (usage.RequestsMade >= usage.Budget)
        {
            throw new ExternalProviderException(
                $"SofaScore request budget of {usage.Budget} calls was reached.");
        }

        await SofaScoreRequestLimiter.WaitAsync(rapidApiOptions, cancellationToken);
        using var message = new HttpRequestMessage(HttpMethod.Get, requestUri);
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        message.Headers.TryAddWithoutValidation("X-RapidAPI-Key", rapidApiOptions.ApiKey.Trim());
        message.Headers.TryAddWithoutValidation("X-RapidAPI-Host", rapidApiOptions.Host.Trim());

        using var response = await httpClient.SendAsync(
            message,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        usage.RequestsMade++;
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning(
                "RapidAPI SofaScore request failed with status {StatusCode} for {Path}.",
                (int)response.StatusCode,
                requestUri.AbsolutePath);
            throw new ExternalProviderException(
                $"RapidAPI SofaScore returned {(int)response.StatusCode} for {requestUri.AbsolutePath}. Check quota, plan access and RapidApi host/base URL.");
        }

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        using var __ = JsonDocument.Parse(json);
        await SaveCacheAsync(cacheKey, json, cacheDurationMinutes, cancellationToken);
        return json;
    }

    private async Task SaveCacheAsync(
        string cacheKey,
        string json,
        int cacheDurationMinutes,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var snapshot = await dbContext.ExternalImportSnapshots
            .SingleOrDefaultAsync(item => item.CacheKey == cacheKey, cancellationToken);
        if (snapshot is null)
        {
            snapshot = new ExternalImportSnapshot
            {
                CacheKey = cacheKey,
                Provider = "RapidAPI SofaScore"
            };
            await dbContext.ExternalImportSnapshots.AddAsync(snapshot, cancellationToken);
        }

        snapshot.PayloadJson = json;
        snapshot.FetchedAtUtc = now;
        snapshot.ExpiresAtUtc = now.AddMinutes(Math.Max(cacheDurationMinutes, 1));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static List<MatchedEvent> MatchLocalEvents(
        IReadOnlyCollection<SofaScoreEvent> events,
        IReadOnlyCollection<ExternalMetricLocalMatch> localMatches,
        Guid selectedLocalTeamId,
        long selectedExternalTeamId,
        int maxMatches)
    {
        var availableMatches = localMatches.ToDictionary(match => match.MatchId);
        var result = new List<MatchedEvent>();
        foreach (var eventItem in events.Where(item => item.IsFinished && item.HasPlayerStatistics))
        {
            var selectedTeamIsHome = eventItem.HomeTeamId == selectedExternalTeamId;
            var localMatch = availableMatches.Values
                .Where(match => selectedTeamIsHome
                    ? match.HomeTeamId == selectedLocalTeamId
                    : match.AwayTeamId == selectedLocalTeamId)
                .Select(match => new
                {
                    Match = match,
                    Difference = (match.MatchDateUtc - eventItem.StartUtc).Duration()
                })
                .Where(item => item.Difference <= TimeSpan.FromHours(6))
                .OrderBy(item => item.Difference)
                .Select(item => item.Match)
                .FirstOrDefault();
            if (localMatch is null)
            {
                continue;
            }

            result.Add(new MatchedEvent(eventItem, localMatch));
            availableMatches.Remove(localMatch.MatchId);
            if (result.Count >= maxMatches)
            {
                break;
            }
        }

        return result;
    }

    private static IReadOnlyCollection<SofaScoreEvent> ReadEvents(string json, long selectedTeamId)
    {
        using var document = JsonDocument.Parse(json);
        if (!TryFindArray(document.RootElement, "events", out var events))
        {
            return [];
        }

        var result = new List<SofaScoreEvent>();
        foreach (var item in events.EnumerateArray())
        {
            var id = GetInt64(item, "id");
            var timestamp = GetInt64(item, "startTimestamp");
            var homeTeamId = GetNestedInt64(item, "homeTeam", "id");
            var awayTeamId = GetNestedInt64(item, "awayTeam", "id");
            if (!id.HasValue ||
                !timestamp.HasValue ||
                !homeTeamId.HasValue ||
                !awayTeamId.HasValue ||
                (homeTeamId != selectedTeamId && awayTeamId != selectedTeamId))
            {
                continue;
            }

            var tournament = GetObject(item, "tournament");
            var uniqueTournament = tournament.HasValue
                ? GetObject(tournament.Value, "uniqueTournament")
                : null;
            var season = GetObject(item, "season");
            result.Add(new SofaScoreEvent(
                id.Value,
                DateTimeOffset.FromUnixTimeSeconds(timestamp.Value).UtcDateTime,
                homeTeamId.Value,
                awayTeamId.Value,
                GetNestedString(item, "status", "type")
                    ?.Equals("finished", StringComparison.OrdinalIgnoreCase) == true,
                GetBoolean(item, "hasEventPlayerStatistics"),
                uniqueTournament.HasValue ? GetInt64(uniqueTournament.Value, "id") ?? 0 : 0,
                season.HasValue ? GetInt64(season.Value, "id") ?? 0 : 0,
                uniqueTournament.HasValue
                    ? GetString(uniqueTournament.Value, "name") ?? string.Empty
                    : string.Empty,
                season.HasValue ? GetString(season.Value, "name") ?? string.Empty : string.Empty));
        }

        return result.OrderByDescending(item => item.StartUtc).ToList();
    }

    private static IReadOnlyCollection<ExternalMetricSeed> ReadOverallPlayerMetrics(
        string json,
        long selectedTeamId,
        DateTime recordedAtUtc)
    {
        using var document = JsonDocument.Parse(json);
        if (!TryGetProperty(document.RootElement, "topPlayers", out var topPlayers) ||
            topPlayers.ValueKind != JsonValueKind.Object)
        {
            return [];
        }

        var result = new List<ExternalMetricSeed>();
        var appearancesAdded = new HashSet<long>();
        foreach (var category in topPlayers.EnumerateObject())
        {
            if (category.Value.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var item in category.Value.EnumerateArray())
            {
                var player = GetObject(item, "player");
                var statistics = GetObject(item, "statistics");
                var teamId = GetNestedInt64(item, "team", "id");
                var playerId = player.HasValue ? GetInt64(player.Value, "id") : null;
                var playerName = player.HasValue ? GetString(player.Value, "name") : null;
                if (!playerId.HasValue ||
                    !statistics.HasValue ||
                    (teamId.HasValue && teamId != selectedTeamId))
                {
                    continue;
                }

                var sourceProperty = category.Name.Equals("freeKickGoal", StringComparison.OrdinalIgnoreCase)
                    ? "freeKickGoal"
                    : category.Name;
                if (TryGetDecimal(statistics.Value, sourceProperty, out var value))
                {
                    var metricName = ToMetricName(category.Name);
                    result.Add(CreatePlayerMetric(
                        metricName,
                        value,
                        GetMetricUnit(metricName),
                        playerId.Value,
                        playerName,
                        null,
                        recordedAtUtc));
                }

                if (appearancesAdded.Add(playerId.Value) &&
                    TryGetDecimal(statistics.Value, "appearances", out var appearances))
                {
                    result.Add(CreatePlayerMetric(
                        "Appearances",
                        appearances,
                        "matches",
                        playerId.Value,
                        playerName,
                        null,
                        recordedAtUtc));
                }
            }
        }

        return result;
    }

    private static IReadOnlyCollection<ExternalMetricSeed> ReadOverallTeamMetrics(
        string json,
        Guid teamId,
        DateTime recordedAtUtc)
    {
        using var document = JsonDocument.Parse(json);
        if (!TryGetProperty(document.RootElement, "statistics", out var statistics) ||
            statistics.ValueKind != JsonValueKind.Object)
        {
            return [];
        }

        var result = new List<ExternalMetricSeed>();
        foreach (var property in statistics.EnumerateObject())
        {
            if (!TeamOverallMetrics.Contains(property.Name) ||
                !TryGetDecimal(property.Value, out var value))
            {
                continue;
            }

            var metricName = ToMetricName(property.Name);
            result.Add(new ExternalMetricSeed
            {
                Name = metricName,
                Value = value,
                Unit = GetMetricUnit(metricName),
                Scope = MetricScope.Team,
                TeamId = teamId,
                RecordedAtUtc = recordedAtUtc
            });
        }

        return result;
    }

    private static IReadOnlyCollection<ExternalMetricSeed> ReadPlayerMatchMetrics(
        string json,
        long selectedTeamId,
        Guid matchId,
        DateTime recordedAtUtc)
    {
        using var document = JsonDocument.Parse(json);
        var result = new List<ExternalMetricSeed>();
        foreach (var side in new[] { "home", "away" })
        {
            if (!TryGetProperty(document.RootElement, side, out var sideValue) ||
                !TryFindArray(sideValue, "players", out var players))
            {
                continue;
            }

            foreach (var item in players.EnumerateArray())
            {
                var teamId = GetInt64(item, "teamId");
                var player = GetObject(item, "player");
                var statistics = GetObject(item, "statistics");
                var playerId = player.HasValue ? GetInt64(player.Value, "id") : null;
                if (teamId != selectedTeamId ||
                    !player.HasValue ||
                    !playerId.HasValue ||
                    !statistics.HasValue)
                {
                    continue;
                }

                var playerName = GetString(player.Value, "name");
                foreach (var definition in PlayerMatchMetrics)
                {
                    if (!TryGetDecimal(statistics.Value, definition.Key, out var value))
                    {
                        continue;
                    }

                    result.Add(CreatePlayerMetric(
                        definition.Value.Name,
                        value,
                        definition.Value.Unit,
                        playerId.Value,
                        playerName,
                        matchId,
                        recordedAtUtc));
                }
            }
        }

        return result;
    }

    private static IReadOnlyCollection<ExternalMetricSeed> ReadTeamMatchMetrics(
        string json,
        ExternalMetricLocalMatch localMatch,
        DateTime recordedAtUtc)
    {
        using var document = JsonDocument.Parse(json);
        if (!TryFindArray(document.RootElement, "statistics", out var periods))
        {
            return [];
        }

        var period = periods.EnumerateArray()
            .FirstOrDefault(item =>
                string.Equals(GetString(item, "period"), "ALL", StringComparison.OrdinalIgnoreCase));
        if (period.ValueKind != JsonValueKind.Object)
        {
            period = periods.EnumerateArray().FirstOrDefault();
        }

        if (period.ValueKind != JsonValueKind.Object ||
            !TryFindArray(period, "groups", out var groups))
        {
            return [];
        }

        var result = new List<ExternalMetricSeed>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in groups.EnumerateArray())
        {
            if (!TryFindArray(group, "statisticsItems", out var items))
            {
                continue;
            }

            foreach (var item in items.EnumerateArray())
            {
                var sourceName = GetString(item, "key") ?? GetString(item, "name");
                if (string.IsNullOrWhiteSpace(sourceName))
                {
                    continue;
                }

                var metricName = ToMetricName(sourceName);
                var unit = GetTeamMatchUnit(item, metricName);
                AddTeamMatchMetric(
                    result,
                    seen,
                    item,
                    "homeValue",
                    "home",
                    metricName,
                    unit,
                    localMatch.HomeTeamId,
                    localMatch.MatchId,
                    recordedAtUtc);
                AddTeamMatchMetric(
                    result,
                    seen,
                    item,
                    "awayValue",
                    "away",
                    metricName,
                    unit,
                    localMatch.AwayTeamId,
                    localMatch.MatchId,
                    recordedAtUtc);
            }
        }

        return result;
    }

    private static void AddTeamMatchMetric(
        ICollection<ExternalMetricSeed> target,
        ISet<string> seen,
        JsonElement item,
        string numericProperty,
        string displayProperty,
        string metricName,
        string unit,
        Guid teamId,
        Guid matchId,
        DateTime recordedAtUtc)
    {
        if (!TryGetDecimal(item, numericProperty, out var value) &&
            !TryParseDisplayDecimal(GetString(item, displayProperty), out value))
        {
            return;
        }

        var key = $"{teamId}|{metricName}";
        if (!seen.Add(key))
        {
            return;
        }

        target.Add(new ExternalMetricSeed
        {
            Name = metricName,
            Value = value,
            Unit = unit,
            Scope = MetricScope.Team,
            TeamId = teamId,
            MatchId = matchId,
            RecordedAtUtc = recordedAtUtc
        });
    }

    private static ExternalMetricSeed CreatePlayerMetric(
        string name,
        decimal value,
        string unit,
        long playerId,
        string? playerName,
        Guid? matchId,
        DateTime recordedAtUtc)
        => new()
        {
            Name = name,
            Value = value,
            Unit = unit,
            Scope = MetricScope.Player,
            SofaScorePlayerId = playerId,
            PlayerName = playerName,
            MatchId = matchId,
            RecordedAtUtc = recordedAtUtc
        };

    private static string GetTeamMatchUnit(JsonElement item, string metricName)
    {
        var valueType = GetString(item, "valueType");
        if (string.Equals(valueType, "percentage", StringComparison.OrdinalIgnoreCase) ||
            metricName.Contains("Possession", StringComparison.OrdinalIgnoreCase) ||
            metricName.EndsWith("Percentage", StringComparison.OrdinalIgnoreCase))
        {
            return "percent";
        }

        return GetMetricUnit(metricName);
    }

    private static string GetMetricUnit(string metricName)
    {
        if (metricName.Contains("Rating", StringComparison.OrdinalIgnoreCase))
        {
            return "rating";
        }

        if (metricName.Contains("Percentage", StringComparison.OrdinalIgnoreCase) ||
            metricName.EndsWith("Percent", StringComparison.OrdinalIgnoreCase) ||
            metricName.Contains("Possession", StringComparison.OrdinalIgnoreCase))
        {
            return "percent";
        }

        if (metricName.Contains("Shot", StringComparison.OrdinalIgnoreCase))
        {
            return "shots";
        }

        if (metricName.Equals("Goals", StringComparison.OrdinalIgnoreCase) ||
            metricName.EndsWith("Goals", StringComparison.OrdinalIgnoreCase) ||
            metricName.Equals("ExpectedGoals", StringComparison.OrdinalIgnoreCase) ||
            metricName.Equals("GoalsPrevented", StringComparison.OrdinalIgnoreCase))
        {
            return "goals";
        }

        if (metricName.Equals("GoalsAssistsSum", StringComparison.OrdinalIgnoreCase))
        {
            return "contributions";
        }

        if (metricName.Contains("Assist", StringComparison.OrdinalIgnoreCase))
        {
            return "assists";
        }

        if (metricName.Contains("Pass", StringComparison.OrdinalIgnoreCase))
        {
            return "passes";
        }

        if (metricName.Contains("Card", StringComparison.OrdinalIgnoreCase))
        {
            return "cards";
        }

        return metricName.Equals("Matches", StringComparison.OrdinalIgnoreCase) ||
               metricName.Equals("Appearances", StringComparison.OrdinalIgnoreCase)
            ? "matches"
            : "count";
    }

    private static string ToMetricName(string value)
    {
        var builder = new StringBuilder(value.Length);
        var uppercaseNext = true;
        foreach (var character in value)
        {
            if (!char.IsLetterOrDigit(character))
            {
                uppercaseNext = true;
                continue;
            }

            builder.Append(uppercaseNext ? char.ToUpperInvariant(character) : character);
            uppercaseNext = false;
        }

        return builder.ToString();
    }

    private static IReadOnlyCollection<TeamCandidate> ReadTeamCandidates(JsonElement root)
    {
        if (!TryFindArray(root, "results", out var results) &&
            !TryFindArray(root, "data", out results))
        {
            return [];
        }

        var candidates = new List<TeamCandidate>();
        foreach (var result in results.EnumerateArray())
        {
            var entity = GetObject(result, "entity") ?? result;
            var type = GetString(result, "type") ?? GetString(entity, "type");
            if (string.IsNullOrWhiteSpace(type) ||
                !type.Contains("team", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var id = GetInt64(entity, "id");
            var name = GetString(entity, "name");
            if (!id.HasValue || string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            candidates.Add(new TeamCandidate(
                id.Value,
                name,
                GetNestedString(entity, "country", "name"),
                GetNestedString(entity, "sport", "name") ??
                GetNestedString(entity, "sport", "slug"),
                GetString(entity, "gender")));
        }

        return candidates;
    }

    private static JsonElement? GetObject(JsonElement element, string propertyName)
        => TryGetProperty(element, propertyName, out var value) &&
           value.ValueKind == JsonValueKind.Object
            ? value
            : null;

    private static string? GetNestedString(
        JsonElement element,
        string propertyName,
        string nestedPropertyName)
    {
        var nested = GetObject(element, propertyName);
        return nested.HasValue ? GetString(nested.Value, nestedPropertyName) : null;
    }

    private static long? GetNestedInt64(
        JsonElement element,
        string propertyName,
        string nestedPropertyName)
    {
        var nested = GetObject(element, propertyName);
        return nested.HasValue ? GetInt64(nested.Value, nestedPropertyName) : null;
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        if (!TryGetProperty(element, propertyName, out var value))
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    private static long? GetInt64(JsonElement element, string propertyName)
    {
        if (!TryGetProperty(element, propertyName, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number))
        {
            return number;
        }

        return value.ValueKind == JsonValueKind.String &&
               long.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number)
            ? number
            : null;
    }

    private static bool GetBoolean(JsonElement element, string propertyName)
        => TryGetProperty(element, propertyName, out var value) &&
           value.ValueKind is JsonValueKind.True;

    private static bool TryGetDecimal(
        JsonElement element,
        string propertyName,
        out decimal value)
    {
        if (TryGetProperty(element, propertyName, out var property))
        {
            return TryGetDecimal(property, out value);
        }

        value = default;
        return false;
    }

    private static bool TryGetDecimal(JsonElement element, out decimal value)
    {
        if (element.ValueKind == JsonValueKind.Number && element.TryGetDecimal(out value))
        {
            return true;
        }

        if (element.ValueKind == JsonValueKind.String &&
            decimal.TryParse(
                element.GetString(),
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out value))
        {
            return true;
        }

        value = default;
        return false;
    }

    private static bool TryParseDisplayDecimal(string? displayValue, out decimal value)
    {
        var normalized = displayValue?.Replace("%", string.Empty, StringComparison.Ordinal).Trim();
        return decimal.TryParse(
            normalized,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out value);
    }

    private static bool TryFindArray(
        JsonElement element,
        string propertyName,
        out JsonElement result)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (TryGetProperty(element, propertyName, out result) &&
                result.ValueKind == JsonValueKind.Array)
            {
                return true;
            }

            foreach (var property in element.EnumerateObject())
            {
                if (TryFindArray(property.Value, propertyName, out result))
                {
                    return true;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                if (TryFindArray(item, propertyName, out result))
                {
                    return true;
                }
            }
        }

        result = default;
        return false;
    }

    private static bool TryGetProperty(
        JsonElement element,
        string propertyName,
        out JsonElement result)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
                {
                    result = property.Value;
                    return true;
                }
            }
        }

        result = default;
        return false;
    }

    private static string NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var decomposed = value.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var pendingSpace = false;
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                if (pendingSpace && builder.Length > 0)
                {
                    builder.Append(' ');
                }

                builder.Append(char.ToLowerInvariant(character));
                pendingSpace = false;
            }
            else
            {
                pendingSpace = true;
            }
        }

        return builder.ToString();
    }

    private sealed class RequestUsage(int budget)
    {
        public int Budget { get; } = budget;
        public int RequestsMade { get; set; }
        public int CacheHits { get; set; }
    }

    private sealed record MetricDefinition(string Name, string Unit);
    private sealed record TeamCandidate(long Id, string Name, string? Country, string? Sport, string? Gender);
    private sealed record MatchedEvent(SofaScoreEvent Event, ExternalMetricLocalMatch LocalMatch);
    private sealed record SofaScoreEvent(
        long Id,
        DateTime StartUtc,
        long HomeTeamId,
        long AwayTeamId,
        bool IsFinished,
        bool HasPlayerStatistics,
        long TournamentId,
        long SeasonId,
        string Competition,
        string Season);
}
