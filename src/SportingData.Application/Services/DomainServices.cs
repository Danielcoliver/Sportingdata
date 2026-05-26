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
        if (await teamRepository.ExistsByNameAsync(request.Name.Trim(), null, cancellationToken))
        {
            throw new ConflictException("A team with this name already exists.");
        }

        var team = new Team
        {
            Name = request.Name.Trim(),
            ShortCode = request.ShortCode.Trim().ToUpperInvariant(),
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

        if (await teamRepository.ExistsByNameAsync(request.Name.Trim(), id, cancellationToken))
        {
            throw new ConflictException("A team with this name already exists.");
        }

        team.Name = request.Name.Trim();
        team.ShortCode = request.ShortCode.Trim().ToUpperInvariant();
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
        CrestUrl = team.CrestUrl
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
        AwayScore = match.AwayScore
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
                if (request.PlayerId is null)
                {
                    throw new ConflictException("Player metrics require a player identifier.");
                }

                _ = await playerRepository.GetByIdAsync(request.PlayerId.Value, cancellationToken)
                    ?? throw new NotFoundException("Player not found.");
                break;
            case MetricScope.Team:
                if (request.TeamId is null)
                {
                    throw new ConflictException("Team metrics require a team identifier.");
                }

                _ = await teamRepository.GetByIdAsync(request.TeamId.Value, cancellationToken)
                    ?? throw new NotFoundException("Team not found.");
                break;
            case MetricScope.Match:
                if (request.MatchId is null)
                {
                    throw new ConflictException("Match metrics require a match identifier.");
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
    IUnitOfWork unitOfWork) : IImportService
{
    public async Task<ImportSummaryResponse> ImportAsync(bool useSampleData, CancellationToken cancellationToken = default)
    {
        var payload = await externalSportsDataService.FetchAsync(useSampleData, cancellationToken);
        if (payload.Teams.Count == 0 &&
            payload.Players.Count == 0 &&
            payload.Matches.Count == 0 &&
            payload.Metrics.Count == 0)
        {
            throw new InvalidOperationException(
                "The configured external provider returned no data. Check the API settings or run the sample import.");
        }

        var summary = new ImportSummaryResponse();

        var teams = await teamRepository.GetAllAsync(cancellationToken);
        var teamsByCode = teams.ToDictionary(t => t.ShortCode, StringComparer.OrdinalIgnoreCase);

        foreach (var teamSeed in payload.Teams)
        {
            if (teamsByCode.TryGetValue(teamSeed.ShortCode, out var existingTeam))
            {
                if (!string.IsNullOrWhiteSpace(teamSeed.CrestUrl) &&
                    !string.Equals(existingTeam.CrestUrl, teamSeed.CrestUrl.Trim(), StringComparison.Ordinal))
                {
                    existingTeam.CrestUrl = teamSeed.CrestUrl.Trim();
                    existingTeam.UpdatedAtUtc = DateTime.UtcNow;
                }

                continue;
            }

            var team = new Team
            {
                Name = teamSeed.Name.Trim(),
                ShortCode = teamSeed.ShortCode.Trim().ToUpperInvariant(),
                Country = teamSeed.Country.Trim(),
                CoachName = teamSeed.CoachName.Trim(),
                CrestUrl = string.IsNullOrWhiteSpace(teamSeed.CrestUrl) ? null : teamSeed.CrestUrl.Trim()
            };

            await teamRepository.AddAsync(team, cancellationToken);
            teamsByCode[team.ShortCode] = team;
            summary.TeamsImported++;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var existingPlayers = await playerRepository.GetAllAsync(null, cancellationToken);

        foreach (var playerSeed in payload.Players)
        {
            if (!teamsByCode.TryGetValue(playerSeed.TeamShortCode, out var team))
            {
                continue;
            }

            var key = $"{playerSeed.FullName}|{team.Id}";
            if (existingPlayers.Any(p => string.Equals($"{p.FullName}|{p.TeamId}", key, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var player = new Player
            {
                FullName = playerSeed.FullName.Trim(),
                Position = playerSeed.Position.Trim(),
                ShirtNumber = playerSeed.ShirtNumber,
                BirthDate = playerSeed.BirthDate,
                TeamId = team.Id
            };

            await playerRepository.AddAsync(player, cancellationToken);
            existingPlayers.Add(player);
            summary.PlayersImported++;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var matchSeed in payload.Matches)
        {
            if (!teamsByCode.TryGetValue(matchSeed.HomeTeamShortCode, out var homeTeam) ||
                !teamsByCode.TryGetValue(matchSeed.AwayTeamShortCode, out var awayTeam))
            {
                continue;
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

            if (!string.IsNullOrWhiteSpace(metricSeed.TeamShortCode) &&
                teamsByCode.TryGetValue(metricSeed.TeamShortCode, out var metricTeam))
            {
                teamId = metricTeam.Id;
            }

            if (!string.IsNullOrWhiteSpace(metricSeed.PlayerName) &&
                playersByName.TryGetValue(metricSeed.PlayerName, out var metricPlayer))
            {
                playerId = metricPlayer.Id;
            }

            var metricName = metricSeed.Name.Trim();
            var metricUnit = metricSeed.Unit.Trim();
            var importKey = BuildImportMetricKey(metricName, metricUnit, metricSeed.Scope, teamId, playerId, null);

            if (metricsByImportKey.TryGetValue(importKey, out var existingMetric))
            {
                existingMetric.Value = metricSeed.Value;
                existingMetric.Unit = metricUnit;
                existingMetric.TeamId = teamId;
                existingMetric.PlayerId = playerId;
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
                RecordedAtUtc = metricSeed.RecordedAtUtc
            };

            await metricRepository.AddAsync(metric, cancellationToken);
            metricsByImportKey[importKey] = metric;

            summary.MetricsImported++;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return summary;
    }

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
