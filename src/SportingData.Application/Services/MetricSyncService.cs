using System.Globalization;
using System.Text;
using SportingData.Application.Abstractions;
using SportingData.Application.Common;
using SportingData.Application.Models;
using SportingData.Domain.Entities;
using SportingData.Domain.Enums;

namespace SportingData.Application.Services;

public sealed class MetricSyncService(
    IExternalMetricDataService externalMetricDataService,
    ITeamRepository teamRepository,
    IPlayerRepository playerRepository,
    IMatchRepository matchRepository,
    IMetricRepository metricRepository,
    IUnitOfWork unitOfWork) : IMetricSyncService
{
    public async Task<MetricSyncResponse> SyncAsync(
        MetricSyncRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!request.IncludeOverall && !request.IncludeMatches)
        {
            throw new BadRequestException("Select overall metrics, match metrics, or both.");
        }

        if (request.IncludeMatches && request.MaxMatches == 0)
        {
            throw new BadRequestException("MaxMatches must be greater than zero when match metrics are enabled.");
        }

        var team = await teamRepository.GetByIdAsync(request.TeamId, cancellationToken)
            ?? throw new NotFoundException("Team not found.");
        var localMatches = await matchRepository.GetAllAsync(
            new MatchFilter { TeamId = team.Id },
            cancellationToken);

        var payload = await externalMetricDataService.FetchAsync(
            new ExternalMetricSyncRequest
            {
                TeamId = team.Id,
                TeamName = team.Name,
                TeamCountry = team.Country,
                SofaScoreTeamId = team.SofaScoreTeamId,
                MaxMatches = request.MaxMatches,
                IncludeOverall = request.IncludeOverall,
                IncludeMatches = request.IncludeMatches,
                LocalMatches = localMatches
                    .Select(match => new ExternalMetricLocalMatch
                    {
                        MatchId = match.Id,
                        HomeTeamId = match.HomeTeamId,
                        AwayTeamId = match.AwayTeamId,
                        MatchDateUtc = match.MatchDateUtc
                    })
                    .ToList()
            },
            cancellationToken);

        return await unitOfWork.ExecuteInTransactionAsync(
            transactionCancellationToken => PersistAsync(
                team,
                localMatches,
                payload,
                transactionCancellationToken),
            cancellationToken);
    }

    private async Task<MetricSyncResponse> PersistAsync(
        Team selectedTeam,
        IReadOnlyCollection<Match> localMatches,
        ExternalMetricSyncPayload payload,
        CancellationToken cancellationToken)
    {
        selectedTeam.SofaScoreTeamId = payload.SofaScoreTeamId;

        var teams = await teamRepository.GetAllAsync(cancellationToken);
        var teamsById = teams.ToDictionary(team => team.Id);
        var matchesById = localMatches.ToDictionary(match => match.Id);

        foreach (var matchSeed in payload.Matches)
        {
            if (!matchesById.TryGetValue(matchSeed.MatchId, out var match))
            {
                continue;
            }

            match.SofaScoreEventId = matchSeed.SofaScoreEventId;
            if (teamsById.TryGetValue(match.HomeTeamId, out var homeTeam))
            {
                SetExternalTeamId(homeTeam, matchSeed.SofaScoreHomeTeamId);
            }

            if (teamsById.TryGetValue(match.AwayTeamId, out var awayTeam))
            {
                SetExternalTeamId(awayTeam, matchSeed.SofaScoreAwayTeamId);
            }
        }

        var players = await playerRepository.GetAllAsync(selectedTeam.Id, cancellationToken);
        var playersByExternalId = players
            .Where(player => player.SofaScorePlayerId.HasValue)
            .GroupBy(player => player.SofaScorePlayerId!.Value)
            .Where(group => group.Count() == 1)
            .ToDictionary(group => group.Key, group => group.Single());
        var playersByName = players
            .GroupBy(player => NormalizeText(player.FullName))
            .Where(group => group.Count() == 1)
            .ToDictionary(group => group.Key, group => group.Single(), StringComparer.Ordinal);

        var existingMetrics = await metricRepository.GetAllAsync(new MetricFilter(), cancellationToken);
        var metricsByKey = new Dictionary<string, Metric>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in existingMetrics.GroupBy(BuildMetricKey, StringComparer.OrdinalIgnoreCase))
        {
            var primary = group
                .OrderByDescending(metric => metric.RecordedAtUtc)
                .ThenByDescending(metric => metric.CreatedAtUtc)
                .First();
            metricsByKey[group.Key] = primary;

            foreach (var duplicate in group.Skip(1))
            {
                duplicate.IsArchived = true;
            }
        }

        var response = new MetricSyncResponse
        {
            TeamId = selectedTeam.Id,
            TeamName = selectedTeam.Name,
            Competition = payload.Competition,
            Season = payload.Season,
            RequestBudget = payload.RequestBudget,
            RequestsMade = payload.RequestsMade,
            CacheHits = payload.CacheHits,
            MatchesProcessed = payload.Matches.Count,
            MatchesSkipped = payload.MatchesSkipped
        };
        var matchedPlayers = new HashSet<long>();
        var skippedPlayers = new HashSet<string>(StringComparer.Ordinal);

        foreach (var seed in payload.Metrics)
        {
            Guid? playerId = null;
            if (seed.Scope == MetricScope.Player)
            {
                var player = ResolvePlayer(seed, playersByExternalId, playersByName);
                if (player is null)
                {
                    skippedPlayers.Add(
                        seed.SofaScorePlayerId?.ToString(CultureInfo.InvariantCulture)
                        ?? NormalizeText(seed.PlayerName));
                    continue;
                }

                playerId = player.Id;
                if (seed.SofaScorePlayerId.HasValue)
                {
                    matchedPlayers.Add(seed.SofaScorePlayerId.Value);
                    if (!player.SofaScorePlayerId.HasValue)
                    {
                        player.SofaScorePlayerId = seed.SofaScorePlayerId;
                        playersByExternalId[seed.SofaScorePlayerId.Value] = player;
                    }
                }
            }

            if (seed.Scope == MetricScope.Team &&
                (!seed.TeamId.HasValue || !teamsById.ContainsKey(seed.TeamId.Value)))
            {
                continue;
            }

            if (seed.MatchId.HasValue && !matchesById.ContainsKey(seed.MatchId.Value))
            {
                continue;
            }

            var key = BuildMetricKey(
                seed.Name,
                seed.Scope,
                seed.TeamId,
                playerId,
                seed.MatchId);
            if (metricsByKey.TryGetValue(key, out var existing))
            {
                existing.Value = seed.Value;
                existing.Unit = seed.Unit;
                existing.RecordedAtUtc = seed.RecordedAtUtc;
                existing.IsArchived = false;
            }
            else
            {
                existing = new Metric
                {
                    Name = seed.Name,
                    Value = seed.Value,
                    Unit = seed.Unit,
                    Scope = seed.Scope,
                    TeamId = seed.TeamId,
                    PlayerId = playerId,
                    MatchId = seed.MatchId,
                    RecordedAtUtc = seed.RecordedAtUtc
                };
                await metricRepository.AddAsync(existing, cancellationToken);
                metricsByKey[key] = existing;
            }

            IncrementMetricCount(response, seed);
        }

        response.PlayersMatched = matchedPlayers.Count;
        response.PlayersSkipped = skippedPlayers.Count;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return response;
    }

    private static Player? ResolvePlayer(
        ExternalMetricSeed seed,
        IReadOnlyDictionary<long, Player> playersByExternalId,
        IReadOnlyDictionary<string, Player> playersByName)
    {
        if (seed.SofaScorePlayerId.HasValue &&
            playersByExternalId.TryGetValue(seed.SofaScorePlayerId.Value, out var externalMatch))
        {
            return externalMatch;
        }

        var normalizedName = NormalizeText(seed.PlayerName);
        return !string.IsNullOrWhiteSpace(normalizedName) &&
               playersByName.TryGetValue(normalizedName, out var nameMatch)
            ? nameMatch
            : null;
    }

    private static void SetExternalTeamId(Team team, long externalId)
    {
        if (!team.SofaScoreTeamId.HasValue || team.SofaScoreTeamId == externalId)
        {
            team.SofaScoreTeamId = externalId;
        }
    }

    private static void IncrementMetricCount(MetricSyncResponse response, ExternalMetricSeed seed)
    {
        if (seed.Scope == MetricScope.Player && seed.MatchId.HasValue)
        {
            response.PlayerMatchMetricsUpserted++;
        }
        else if (seed.Scope == MetricScope.Player)
        {
            response.PlayerOverallMetricsUpserted++;
        }
        else if (seed.Scope == MetricScope.Team && seed.MatchId.HasValue)
        {
            response.TeamMatchMetricsUpserted++;
        }
        else if (seed.Scope == MetricScope.Team)
        {
            response.TeamOverallMetricsUpserted++;
        }
    }

    private static string BuildMetricKey(Metric metric)
        => BuildMetricKey(
            metric.Name,
            metric.Scope,
            metric.TeamId,
            metric.PlayerId,
            metric.MatchId);

    private static string BuildMetricKey(
        string name,
        MetricScope scope,
        Guid? teamId,
        Guid? playerId,
        Guid? matchId)
        => string.Join(
            '|',
            name.Trim().ToUpperInvariant(),
            ((int)scope).ToString(CultureInfo.InvariantCulture),
            teamId?.ToString() ?? string.Empty,
            playerId?.ToString() ?? string.Empty,
            matchId?.ToString() ?? string.Empty);

    private static string NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var decomposed = value.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString();
    }
}
