using SportingData.Application.Abstractions;
using SportingData.Application.Common;
using SportingData.Application.Models;
using SportingData.Domain.Entities;
using SportingData.Domain.Enums;

namespace SportingData.Application.Services;

public sealed class TeamService(
    ITeamRepository teamRepository,
    IUnitOfWork unitOfWork) : ITeamService
{
    public async Task<IReadOnlyCollection<TeamResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var teams = await teamRepository.GetAllAsync(cancellationToken);
        return teams.Select(Map).ToList();
    }

    public async Task<TeamResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var team = await teamRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Team not found.");

        return Map(team);
    }

    public async Task<TeamResponse> CreateAsync(TeamRequest request, CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        var shortCode = request.ShortCode.Trim().ToUpperInvariant();

        if (await teamRepository.ExistsByNameAsync(name, null, cancellationToken))
        {
            throw new ConflictException("A team with this name already exists.");
        }

        if (await teamRepository.ExistsByShortCodeAsync(shortCode, null, cancellationToken))
        {
            throw new ConflictException("A team with this short code already exists.");
        }

        var team = new Team
        {
            Name = name,
            ShortCode = shortCode,
            Country = request.Country.Trim(),
            CoachName = request.CoachName.Trim(),
            CrestUrl = null
        };

        await teamRepository.AddAsync(team, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(team);
    }

    public async Task<TeamResponse> UpdateAsync(Guid id, TeamRequest request, CancellationToken cancellationToken = default)
    {
        var team = await teamRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Team not found.");

        var name = request.Name.Trim();
        var shortCode = request.ShortCode.Trim().ToUpperInvariant();

        if (await teamRepository.ExistsByNameAsync(name, id, cancellationToken))
        {
            throw new ConflictException("A team with this name already exists.");
        }

        if (await teamRepository.ExistsByShortCodeAsync(shortCode, id, cancellationToken))
        {
            throw new ConflictException("A team with this short code already exists.");
        }

        team.Name = name;
        team.ShortCode = shortCode;
        team.Country = request.Country.Trim();
        team.CoachName = request.CoachName.Trim();
        team.UpdatedAtUtc = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(team);
    }

    public async Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var team = await teamRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Team not found.");

        team.IsArchived = true;
        team.UpdatedAtUtc = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static TeamResponse Map(Team team) => new()
    {
        Id = team.Id,
        Name = team.Name,
        ShortCode = team.ShortCode,
        Country = team.Country,
        CoachName = team.CoachName,
        CrestUrl = team.CrestUrl,
        SofaScoreTeamId = team.SofaScoreTeamId
    };
}

public sealed class PlayerService(
    IPlayerRepository playerRepository,
    ITeamRepository teamRepository,
    IUnitOfWork unitOfWork) : IPlayerService
{
    public async Task<IReadOnlyCollection<PlayerResponse>> GetAllAsync(Guid? teamId, CancellationToken cancellationToken = default)
    {
        var players = await playerRepository.GetAllAsync(teamId, cancellationToken);
        return players.Select(Map).ToList();
    }

    public async Task<PlayerResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var player = await playerRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Player not found.");

        return Map(player);
    }

    public async Task<PlayerResponse> CreateAsync(PlayerRequest request, CancellationToken cancellationToken = default)
    {
        var team = await teamRepository.GetByIdAsync(request.TeamId, cancellationToken)
            ?? throw new NotFoundException("Team not found.");

        var player = new Player
        {
            FullName = request.FullName.Trim(),
            Position = request.Position.Trim(),
            ShirtNumber = request.ShirtNumber,
            BirthDate = request.BirthDate,
            TeamId = team.Id
        };

        await playerRepository.AddAsync(player, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        player.Team = team;
        return Map(player);
    }

    public async Task<PlayerResponse> UpdateAsync(Guid id, PlayerRequest request, CancellationToken cancellationToken = default)
    {
        var player = await playerRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Player not found.");

        var team = await teamRepository.GetByIdAsync(request.TeamId, cancellationToken)
            ?? throw new NotFoundException("Team not found.");

        player.FullName = request.FullName.Trim();
        player.Position = request.Position.Trim();
        player.ShirtNumber = request.ShirtNumber;
        player.BirthDate = request.BirthDate;
        player.TeamId = team.Id;
        player.Team = team;
        player.UpdatedAtUtc = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(player);
    }

    public async Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var player = await playerRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Player not found.");

        player.IsArchived = true;
        player.UpdatedAtUtc = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static PlayerResponse Map(Player player) => new()
    {
        Id = player.Id,
        FullName = player.FullName,
        Position = player.Position,
        ShirtNumber = player.ShirtNumber,
        BirthDate = player.BirthDate,
        SofaScorePlayerId = player.SofaScorePlayerId,
        Nationality = player.Nationality,
        HeightCm = player.HeightCm,
        PreferredFoot = player.PreferredFoot,
        TeamId = player.TeamId,
        TeamName = player.Team?.Name ?? string.Empty
    };
}

public sealed class MatchService(
    IMatchRepository matchRepository,
    ITeamRepository teamRepository,
    IUnitOfWork unitOfWork) : IMatchService
{
    public async Task<IReadOnlyCollection<MatchResponse>> GetAllAsync(MatchFilter filter, CancellationToken cancellationToken = default)
    {
        var matches = await matchRepository.GetAllAsync(filter, cancellationToken);
        return matches.Select(Map).ToList();
    }

    public async Task<MatchResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var match = await matchRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Match not found.");

        return Map(match);
    }

    public async Task<MatchResponse> CreateAsync(MatchRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateRequestAsync(request, null, cancellationToken);

        var homeTeam = await teamRepository.GetByIdAsync(request.HomeTeamId, cancellationToken)
            ?? throw new NotFoundException("Home team not found.");
        var awayTeam = await teamRepository.GetByIdAsync(request.AwayTeamId, cancellationToken)
            ?? throw new NotFoundException("Away team not found.");

        var match = new Match
        {
            HomeTeamId = request.HomeTeamId,
            AwayTeamId = request.AwayTeamId,
            MatchDateUtc = request.MatchDateUtc,
            Competition = request.Competition.Trim(),
            Venue = request.Venue.Trim(),
            HomeScore = request.HomeScore,
            AwayScore = request.AwayScore,
            HomeTeam = homeTeam,
            AwayTeam = awayTeam
        };

        await matchRepository.AddAsync(match, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(match);
    }

    public async Task<MatchResponse> UpdateAsync(Guid id, MatchRequest request, CancellationToken cancellationToken = default)
    {
        var match = await matchRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Match not found.");

        await ValidateRequestAsync(request, id, cancellationToken);

        var homeTeam = await teamRepository.GetByIdAsync(request.HomeTeamId, cancellationToken)
            ?? throw new NotFoundException("Home team not found.");
        var awayTeam = await teamRepository.GetByIdAsync(request.AwayTeamId, cancellationToken)
            ?? throw new NotFoundException("Away team not found.");

        match.HomeTeamId = request.HomeTeamId;
        match.AwayTeamId = request.AwayTeamId;
        match.MatchDateUtc = request.MatchDateUtc;
        match.Competition = request.Competition.Trim();
        match.Venue = request.Venue.Trim();
        match.HomeScore = request.HomeScore;
        match.AwayScore = request.AwayScore;
        match.HomeTeam = homeTeam;
        match.AwayTeam = awayTeam;
        match.UpdatedAtUtc = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(match);
    }

    public async Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var match = await matchRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Match not found.");

        match.IsArchived = true;
        match.UpdatedAtUtc = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task ValidateRequestAsync(MatchRequest request, Guid? ignoreId, CancellationToken cancellationToken)
    {
        if (request.HomeTeamId == request.AwayTeamId)
        {
            throw new ConflictException("A team cannot play against itself.");
        }

        if (request.HomeScore.HasValue != request.AwayScore.HasValue)
        {
            throw new ConflictException("Both scores must be provided together, or both must be omitted.");
        }

        if (await matchRepository.ExistsDuplicateAsync(
            request.HomeTeamId,
            request.AwayTeamId,
            request.MatchDateUtc,
            ignoreId,
            cancellationToken))
        {
            throw new ConflictException("A match with the same teams and date already exists.");
        }
    }

    private static MatchResponse Map(Match match) => new()
    {
        Id = match.Id,
        HomeTeamId = match.HomeTeamId,
        AwayTeamId = match.AwayTeamId,
        HomeTeamName = match.HomeTeam?.Name ?? string.Empty,
        AwayTeamName = match.AwayTeam?.Name ?? string.Empty,
        MatchDateUtc = match.MatchDateUtc,
        Competition = match.Competition,
        Venue = match.Venue,
        HomeScore = match.HomeScore,
        AwayScore = match.AwayScore,
        SofaScoreEventId = match.SofaScoreEventId
    };
}

public sealed class MetricService(
    IMetricRepository metricRepository,
    IPlayerRepository playerRepository,
    ITeamRepository teamRepository,
    IMatchRepository matchRepository,
    IUnitOfWork unitOfWork) : IMetricService
{
    public async Task<IReadOnlyCollection<MetricResponse>> GetAllAsync(MetricFilter filter, CancellationToken cancellationToken = default)
    {
        var metrics = await metricRepository.GetAllAsync(filter, cancellationToken);
        return metrics.Select(Map).ToList();
    }

    public async Task<MetricResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var metric = await metricRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Metric not found.");

        return Map(metric);
    }

    public async Task<MetricResponse> CreateAsync(MetricRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateScopeAsync(request, cancellationToken);

        var metric = new Metric
        {
            Name = request.Name.Trim(),
            Value = request.Value,
            Unit = request.Unit.Trim(),
            Scope = request.Scope,
            PlayerId = request.PlayerId,
            TeamId = request.TeamId,
            MatchId = request.MatchId,
            RecordedAtUtc = request.RecordedAtUtc
        };

        await metricRepository.AddAsync(metric, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(metric);
    }

    public async Task<MetricResponse> UpdateAsync(Guid id, MetricRequest request, CancellationToken cancellationToken = default)
    {
        var metric = await metricRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Metric not found.");

        await ValidateScopeAsync(request, cancellationToken);

        metric.Name = request.Name.Trim();
        metric.Value = request.Value;
        metric.Unit = request.Unit.Trim();
        metric.Scope = request.Scope;
        metric.PlayerId = request.PlayerId;
        metric.TeamId = request.TeamId;
        metric.MatchId = request.MatchId;
        metric.RecordedAtUtc = request.RecordedAtUtc;
        metric.UpdatedAtUtc = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(metric);
    }

    public async Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var metric = await metricRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Metric not found.");

        metric.IsArchived = true;
        metric.UpdatedAtUtc = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task ValidateScopeAsync(MetricRequest request, CancellationToken cancellationToken)
    {
        switch (request.Scope)
        {
            case MetricScope.Player:
                if (request.PlayerId is null || request.TeamId is not null)
                {
                    throw new ConflictException("Player metrics must reference a player and may optionally reference a match.");
                }

                var player = await playerRepository.GetByIdAsync(request.PlayerId.Value, cancellationToken)
                    ?? throw new NotFoundException("Player not found.");
                if (request.MatchId.HasValue)
                {
                    var playerMatch = await matchRepository.GetByIdAsync(request.MatchId.Value, cancellationToken)
                        ?? throw new NotFoundException("Match not found.");
                    if (player.TeamId != playerMatch.HomeTeamId && player.TeamId != playerMatch.AwayTeamId)
                    {
                        throw new ConflictException("The player's team does not participate in the referenced match.");
                    }
                }
                break;
            case MetricScope.Team:
                if (request.TeamId is null || request.PlayerId is not null)
                {
                    throw new ConflictException("Team metrics must reference a team and may optionally reference a match.");
                }

                _ = await teamRepository.GetByIdAsync(request.TeamId.Value, cancellationToken)
                    ?? throw new NotFoundException("Team not found.");
                if (request.MatchId.HasValue)
                {
                    var teamMatch = await matchRepository.GetByIdAsync(request.MatchId.Value, cancellationToken)
                        ?? throw new NotFoundException("Match not found.");
                    if (request.TeamId != teamMatch.HomeTeamId && request.TeamId != teamMatch.AwayTeamId)
                    {
                        throw new ConflictException("The referenced team does not participate in the match.");
                    }
                }
                break;
            case MetricScope.Match:
                if (request.MatchId is null || request.PlayerId is not null || request.TeamId is not null)
                {
                    throw new ConflictException("Match metrics must reference only a match.");
                }

                _ = await matchRepository.GetByIdAsync(request.MatchId.Value, cancellationToken)
                    ?? throw new NotFoundException("Match not found.");
                break;
            default:
                throw new ConflictException("Unsupported metric scope.");
        }
    }

    private static MetricResponse Map(Metric metric) => new()
    {
        Id = metric.Id,
        Name = metric.Name,
        Value = metric.Value,
        Unit = metric.Unit,
        Scope = metric.Scope,
        PlayerId = metric.PlayerId,
        TeamId = metric.TeamId,
        MatchId = metric.MatchId,
        RecordedAtUtc = metric.RecordedAtUtc
    };
}

public sealed class ImportService(
    IExternalSportsDataService externalSportsDataService,
    ITeamRepository teamRepository,
    IPlayerRepository playerRepository,
    IMatchRepository matchRepository,
    IMetricRepository metricRepository,
    IUnitOfWork unitOfWork,
    IPlayerProfileEnrichmentService? playerProfileEnrichmentService = null) : IImportService
{
    public async Task<ImportSummaryResponse> ImportAsync(
        bool useSampleData,
        CancellationToken cancellationToken = default,
        string? competitionCode = null,
        int? season = null)
    {
        var payload = await externalSportsDataService.FetchAsync(
            useSampleData,
            cancellationToken,
            competitionCode,
            season);
        if (payload.Teams.Count == 0 &&
            payload.Players.Count == 0 &&
            payload.Matches.Count == 0 &&
            payload.Metrics.Count == 0)
        {
            throw new ExternalProviderException(
                "The configured external provider returned no data. Check the API settings or run the sample import.");
        }

        var playersEnriched = useSampleData || playerProfileEnrichmentService is null
            ? 0
            : await playerProfileEnrichmentService.EnrichAsync(payload, cancellationToken);

        var summary = await unitOfWork.ExecuteInTransactionAsync(
            transactionCancellationToken => ImportPayloadAsync(payload, transactionCancellationToken),
            cancellationToken);
        summary.CoachesFound = payload.Teams
            .Select(team => team.CoachName.Trim())
            .Where(coachName =>
                !string.IsNullOrWhiteSpace(coachName) &&
                !string.Equals(coachName, "Unknown", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();
        summary.PlayersEnriched = playersEnriched;
        summary.UsedCachedData = payload.FromCache;
        summary.SourceFetchedAtUtc = payload.SourceFetchedAtUtc;
        summary.CompetitionCode = payload.CompetitionCode;
        summary.Season = payload.Season;
        return summary;
    }

    private async Task<ImportSummaryResponse> ImportPayloadAsync(
        ExternalImportPayload payload,
        CancellationToken cancellationToken)
    {
        var summary = new ImportSummaryResponse();

        var teams = await teamRepository.GetAllAsync(cancellationToken);
        var teamsByCode = teams.ToDictionary(t => t.ShortCode, StringComparer.OrdinalIgnoreCase);
        var teamsByName = teams
            .GroupBy(team => NormalizeTeamName(team.Name), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var usedShortCodes = new HashSet<string>(teamsByCode.Keys, StringComparer.OrdinalIgnoreCase);
        var payloadTeamsByCode = new Dictionary<string, Team>(StringComparer.OrdinalIgnoreCase);

        foreach (var teamSeed in payload.Teams)
        {
            var teamName = NormalizeTeamName(teamSeed.Name);
            if (string.IsNullOrWhiteSpace(teamName))
            {
                throw new ExternalProviderException("The provider returned a team without a name.");
            }

            Team team;
            if (teamsByName.TryGetValue(teamName, out var existingTeam))
            {
                team = existingTeam;
                ApplyTeamSeed(team, teamSeed);
            }
            else
            {
                var shortCode = TeamCodeUtility.CreateUnique(
                    teamSeed.ShortCode,
                    teamSeed.Name,
                    usedShortCodes);
                team = new Team
                {
                    Name = teamSeed.Name.Trim(),
                    ShortCode = shortCode,
                    Country = teamSeed.Country.Trim(),
                    CoachName = teamSeed.CoachName.Trim(),
                    CrestUrl = string.IsNullOrWhiteSpace(teamSeed.CrestUrl) ? null : teamSeed.CrestUrl.Trim()
                };

                await teamRepository.AddAsync(team, cancellationToken);
                teamsByCode[team.ShortCode] = team;
                teamsByName[teamName] = team;
                summary.TeamsImported++;
            }

            MapPayloadTeam(payloadTeamsByCode, teamSeed.ShortCode, team);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var existingPlayers = await playerRepository.GetAllAsync(null, cancellationToken);

        foreach (var playerSeed in payload.Players)
        {
            if (!TryResolveTeam(
                    playerSeed.TeamShortCode,
                    payloadTeamsByCode,
                    teamsByCode,
                    out var team))
            {
                throw new ExternalProviderException(
                    $"Player '{playerSeed.FullName}' references unknown team code '{playerSeed.TeamShortCode}'.");
            }

            var existingPlayer = existingPlayers.FirstOrDefault(player =>
                player.TeamId == team.Id &&
                ((playerSeed.SofaScorePlayerId.HasValue &&
                  player.SofaScorePlayerId == playerSeed.SofaScorePlayerId) ||
                 (string.Equals(player.FullName, playerSeed.FullName, StringComparison.OrdinalIgnoreCase) &&
                  player.BirthDate == playerSeed.BirthDate)));

            if (existingPlayer is not null)
            {
                ApplyEnrichedProfile(existingPlayer, playerSeed);
                continue;
            }

            var player = new Player
            {
                FullName = playerSeed.FullName.Trim(),
                Position = playerSeed.Position.Trim(),
                ShirtNumber = playerSeed.ShirtNumber,
                BirthDate = playerSeed.BirthDate,
                SofaScorePlayerId = playerSeed.SofaScorePlayerId,
                Nationality = NormalizeOptional(playerSeed.Nationality),
                HeightCm = playerSeed.HeightCm,
                PreferredFoot = NormalizeOptional(playerSeed.PreferredFoot),
                TeamId = team.Id
            };

            await playerRepository.AddAsync(player, cancellationToken);
            existingPlayers.Add(player);
            summary.PlayersImported++;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var matchSeed in payload.Matches)
        {
            if (!TryResolveTeam(
                    matchSeed.HomeTeamShortCode,
                    payloadTeamsByCode,
                    teamsByCode,
                    out var homeTeam) ||
                !TryResolveTeam(
                    matchSeed.AwayTeamShortCode,
                    payloadTeamsByCode,
                    teamsByCode,
                    out var awayTeam))
            {
                throw new ExternalProviderException(
                    $"Match references unknown team codes '{matchSeed.HomeTeamShortCode}' and '{matchSeed.AwayTeamShortCode}'.");
            }

            if (await matchRepository.ExistsDuplicateAsync(homeTeam.Id, awayTeam.Id, matchSeed.MatchDateUtc, null, cancellationToken))
            {
                continue;
            }

            await matchRepository.AddAsync(new Match
            {
                HomeTeamId = homeTeam.Id,
                AwayTeamId = awayTeam.Id,
                MatchDateUtc = matchSeed.MatchDateUtc,
                Competition = matchSeed.Competition.Trim(),
                Venue = matchSeed.Venue.Trim(),
                HomeScore = matchSeed.HomeScore,
                AwayScore = matchSeed.AwayScore
            }, cancellationToken);

            summary.MatchesImported++;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var players = await playerRepository.GetAllAsync(null, cancellationToken);
        var playersByName = players.GroupBy(p => p.FullName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var existingMetrics = await metricRepository.GetAllAsync(new MetricFilter(), cancellationToken);
        var metricsByImportKey = new Dictionary<string, Metric>(StringComparer.OrdinalIgnoreCase);
        foreach (var metricGroup in existingMetrics.GroupBy(
                     metric => BuildImportMetricKey(metric.Name, metric.Unit, metric.Scope, metric.TeamId, metric.PlayerId, metric.MatchId),
                     StringComparer.OrdinalIgnoreCase))
        {
            var primaryMetric = metricGroup
                .OrderByDescending(metric => metric.RecordedAtUtc)
                .ThenByDescending(metric => metric.CreatedAtUtc)
                .First();

            metricsByImportKey[metricGroup.Key] = primaryMetric;

            foreach (var duplicateMetric in metricGroup.Skip(1))
            {
                duplicateMetric.IsArchived = true;
                duplicateMetric.UpdatedAtUtc = DateTime.UtcNow;
            }
        }

        foreach (var metricSeed in payload.Metrics)
        {
            Guid? teamId = null;
            Guid? playerId = null;
            Guid? matchId = null;

            switch (metricSeed.Scope)
            {
                case MetricScope.Player:
                    if (string.IsNullOrWhiteSpace(metricSeed.PlayerName) ||
                        !playersByName.TryGetValue(metricSeed.PlayerName, out var metricPlayer))
                    {
                        throw new ExternalProviderException(
                            $"Player metric '{metricSeed.Name}' references an unknown player.");
                    }

                    playerId = metricPlayer.Id;
                    break;
                case MetricScope.Team:
                    if (string.IsNullOrWhiteSpace(metricSeed.TeamShortCode) ||
                        !TryResolveTeam(
                            metricSeed.TeamShortCode,
                            payloadTeamsByCode,
                            teamsByCode,
                            out var metricTeam))
                    {
                        throw new ExternalProviderException(
                            $"Team metric '{metricSeed.Name}' references an unknown team.");
                    }

                    teamId = metricTeam.Id;
                    break;
                case MetricScope.Match:
                    throw new ExternalProviderException(
                        $"Match metric '{metricSeed.Name}' cannot be imported because the provider payload has no match reference.");
                default:
                    throw new ExternalProviderException($"Metric '{metricSeed.Name}' has an unsupported scope.");
            }

            var metricName = metricSeed.Name.Trim();
            var metricUnit = metricSeed.Unit.Trim();
            var importKey = BuildImportMetricKey(metricName, metricUnit, metricSeed.Scope, teamId, playerId, matchId);

            if (metricsByImportKey.TryGetValue(importKey, out var existingMetric))
            {
                existingMetric.Value = metricSeed.Value;
                existingMetric.Unit = metricUnit;
                existingMetric.TeamId = teamId;
                existingMetric.PlayerId = playerId;
                existingMetric.MatchId = matchId;
                existingMetric.RecordedAtUtc = metricSeed.RecordedAtUtc;
                existingMetric.UpdatedAtUtc = DateTime.UtcNow;
                continue;
            }

            var metric = new Metric
            {
                Name = metricName,
                Value = metricSeed.Value,
                Unit = metricUnit,
                Scope = metricSeed.Scope,
                TeamId = teamId,
                PlayerId = playerId,
                MatchId = matchId,
                RecordedAtUtc = metricSeed.RecordedAtUtc
            };

            await metricRepository.AddAsync(metric, cancellationToken);
            metricsByImportKey[importKey] = metric;

            summary.MetricsImported++;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return summary;
    }

    private static void MapPayloadTeam(
        IDictionary<string, Team> payloadTeamsByCode,
        string payloadShortCode,
        Team team)
    {
        var code = TeamCodeUtility.Normalize(payloadShortCode);
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ExternalProviderException(
                $"Team '{team.Name}' was returned without a usable short code.");
        }

        if (payloadTeamsByCode.TryGetValue(code, out var mappedTeam) && mappedTeam.Id != team.Id)
        {
            throw new ExternalProviderException(
                $"The provider reused team code '{code}' for '{mappedTeam.Name}' and '{team.Name}' in the same payload.");
        }

        payloadTeamsByCode[code] = team;
    }

    private static bool TryResolveTeam(
        string shortCode,
        IReadOnlyDictionary<string, Team> payloadTeamsByCode,
        IReadOnlyDictionary<string, Team> teamsByCode,
        out Team team)
    {
        var code = TeamCodeUtility.Normalize(shortCode);
        if (payloadTeamsByCode.TryGetValue(code, out var payloadTeam))
        {
            team = payloadTeam;
            return true;
        }

        if (teamsByCode.TryGetValue(code, out var persistedTeam))
        {
            team = persistedTeam;
            return true;
        }

        team = null!;
        return false;
    }

    private static void ApplyTeamSeed(Team team, TeamSeed seed)
    {
        var changed = false;
        var name = seed.Name.Trim();
        if (!string.Equals(team.Name, name, StringComparison.Ordinal))
        {
            team.Name = name;
            changed = true;
        }

        if (!string.IsNullOrWhiteSpace(seed.Country) &&
            !string.Equals(seed.Country, "Unknown", StringComparison.OrdinalIgnoreCase))
        {
            var country = seed.Country.Trim();
            if (!string.Equals(team.Country, country, StringComparison.Ordinal))
            {
                team.Country = country;
                changed = true;
            }
        }

        if (!string.IsNullOrWhiteSpace(seed.CoachName) &&
            !string.Equals(seed.CoachName, "Unknown", StringComparison.OrdinalIgnoreCase))
        {
            var coachName = seed.CoachName.Trim();
            if (!string.Equals(team.CoachName, coachName, StringComparison.Ordinal))
            {
                team.CoachName = coachName;
                changed = true;
            }
        }

        if (!string.IsNullOrWhiteSpace(seed.CrestUrl))
        {
            var crestUrl = seed.CrestUrl.Trim();
            if (!string.Equals(team.CrestUrl, crestUrl, StringComparison.Ordinal))
            {
                team.CrestUrl = crestUrl;
                changed = true;
            }
        }

        if (changed)
        {
            team.UpdatedAtUtc = DateTime.UtcNow;
        }
    }

    private static string NormalizeTeamName(string? value)
        => string.Join(
            ' ',
            (value ?? string.Empty)
                .Trim()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static void ApplyEnrichedProfile(Player player, PlayerSeed seed)
    {
        var changed = false;

        if (seed.SofaScorePlayerId.HasValue && player.SofaScorePlayerId != seed.SofaScorePlayerId)
        {
            player.SofaScorePlayerId = seed.SofaScorePlayerId;
            changed = true;
        }

        var nationality = NormalizeOptional(seed.Nationality);
        if (nationality is not null && !string.Equals(player.Nationality, nationality, StringComparison.Ordinal))
        {
            player.Nationality = nationality;
            changed = true;
        }

        if (seed.HeightCm is > 0 && player.HeightCm != seed.HeightCm)
        {
            player.HeightCm = seed.HeightCm;
            changed = true;
        }

        var preferredFoot = NormalizeOptional(seed.PreferredFoot);
        if (preferredFoot is not null && !string.Equals(player.PreferredFoot, preferredFoot, StringComparison.Ordinal))
        {
            player.PreferredFoot = preferredFoot;
            changed = true;
        }

        if (changed)
        {
            player.UpdatedAtUtc = DateTime.UtcNow;
        }
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string BuildImportMetricKey(
        string name,
        string unit,
        MetricScope scope,
        Guid? teamId,
        Guid? playerId,
        Guid? matchId)
        => string.Join(
            '|',
            name.Trim().ToUpperInvariant(),
            unit.Trim().ToUpperInvariant(),
            ((int)scope).ToString(),
            teamId?.ToString() ?? string.Empty,
            playerId?.ToString() ?? string.Empty,
            matchId?.ToString() ?? string.Empty);
}
