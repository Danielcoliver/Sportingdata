using SportingData.Domain.Enums;
using System.Text.Json.Serialization;

namespace SportingData.Application.Models;

public sealed class AuthResponse
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }

    [JsonIgnore]
    public string Token { get; set; } = string.Empty;
}

public sealed class TeamResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ShortCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string CoachName { get; set; } = string.Empty;
    public string? CrestUrl { get; set; }
    public long? SofaScoreTeamId { get; set; }
}

public sealed class PlayerResponse
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public int ShirtNumber { get; set; }
    public DateOnly BirthDate { get; set; }
    public long? SofaScorePlayerId { get; set; }
    public string? Nationality { get; set; }
    public int? HeightCm { get; set; }
    public string? PreferredFoot { get; set; }
    public Guid TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
}

public sealed class MatchResponse
{
    public Guid Id { get; set; }
    public Guid HomeTeamId { get; set; }
    public string HomeTeamName { get; set; } = string.Empty;
    public Guid AwayTeamId { get; set; }
    public string AwayTeamName { get; set; } = string.Empty;
    public DateTime MatchDateUtc { get; set; }
    public string Competition { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public int? HomeScore { get; set; }
    public int? AwayScore { get; set; }
    public long? SofaScoreEventId { get; set; }
}

public sealed class MetricResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public string Unit { get; set; } = string.Empty;
    public MetricScope Scope { get; set; }
    public Guid? PlayerId { get; set; }
    public Guid? TeamId { get; set; }
    public Guid? MatchId { get; set; }
    public DateTime RecordedAtUtc { get; set; }
}

public sealed class ImportSummaryResponse
{
    public int TeamsImported { get; set; }
    public int PlayersImported { get; set; }
    public int MatchesImported { get; set; }
    public int MetricsImported { get; set; }
    public int CoachesFound { get; set; }
    public int PlayersEnriched { get; set; }
    public bool UsedCachedData { get; set; }
    public DateTime? SourceFetchedAtUtc { get; set; }
    public string? CompetitionCode { get; set; }
    public int? Season { get; set; }
}

public sealed class MetricSyncResponse
{
    public Guid TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string Competition { get; set; } = string.Empty;
    public string Season { get; set; } = string.Empty;
    public int RequestBudget { get; set; }
    public int RequestsMade { get; set; }
    public int CacheHits { get; set; }
    public int MatchesProcessed { get; set; }
    public int MatchesSkipped { get; set; }
    public int PlayersMatched { get; set; }
    public int PlayersSkipped { get; set; }
    public int PlayerOverallMetricsUpserted { get; set; }
    public int TeamOverallMetricsUpserted { get; set; }
    public int PlayerMatchMetricsUpserted { get; set; }
    public int TeamMatchMetricsUpserted { get; set; }
}

public sealed class ExternalMetricSyncRequest
{
    public Guid TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string TeamCountry { get; set; } = string.Empty;
    public long? SofaScoreTeamId { get; set; }
    public int MaxMatches { get; set; }
    public bool IncludeOverall { get; set; }
    public bool IncludeMatches { get; set; }
    public List<ExternalMetricLocalMatch> LocalMatches { get; set; } = new();
}

public sealed class ExternalMetricLocalMatch
{
    public Guid MatchId { get; set; }
    public Guid HomeTeamId { get; set; }
    public Guid AwayTeamId { get; set; }
    public DateTime MatchDateUtc { get; set; }
}

public sealed class ExternalMetricSyncPayload
{
    public long SofaScoreTeamId { get; set; }
    public string Competition { get; set; } = string.Empty;
    public string Season { get; set; } = string.Empty;
    public int RequestBudget { get; set; }
    public int RequestsMade { get; set; }
    public int CacheHits { get; set; }
    public int MatchesSkipped { get; set; }
    public List<ExternalMetricMatchSeed> Matches { get; set; } = new();
    public List<ExternalMetricSeed> Metrics { get; set; } = new();
}

public sealed class ExternalMetricMatchSeed
{
    public Guid MatchId { get; set; }
    public long SofaScoreEventId { get; set; }
    public long SofaScoreHomeTeamId { get; set; }
    public long SofaScoreAwayTeamId { get; set; }
}

public sealed class ExternalMetricSeed
{
    public string Name { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public string Unit { get; set; } = string.Empty;
    public MetricScope Scope { get; set; }
    public Guid? TeamId { get; set; }
    public Guid? MatchId { get; set; }
    public long? SofaScorePlayerId { get; set; }
    public string? PlayerName { get; set; }
    public DateTime RecordedAtUtc { get; set; }
}

public sealed class CompetitionOptionResponse
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public sealed class TournamentDataResponse
{
    public string CompetitionCode { get; set; } = string.Empty;
    public int Season { get; set; }
    public string Format { get; set; } = string.Empty;
    public bool FromCache { get; set; }
    public DateTime? SourceFetchedAtUtc { get; set; }
    public List<TournamentTeamResponse> Teams { get; set; } = new();
    public List<TournamentMatchResponse> Matches { get; set; } = new();
    public List<TournamentStandingResponse> Standings { get; set; } = new();
    public List<string> ThirdPlaceTargetGroups { get; set; } = new();
    public Dictionary<string, string> ThirdPlaceAssignments { get; set; } = new();
}

public sealed class TournamentTeamResponse
{
    public int ProviderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ShortName { get; set; } = string.Empty;
    public string Tla { get; set; } = string.Empty;
    public string DisplayCode { get; set; } = string.Empty;
    public string? CrestUrl { get; set; }
}

public sealed class TournamentMatchResponse
{
    public int ProviderId { get; set; }
    public DateTime? UtcDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public string? Group { get; set; }
    public int? Matchday { get; set; }
    public int? HomeTeamId { get; set; }
    public string? HomeTeamName { get; set; }
    public string? HomeTeamTla { get; set; }
    public int? AwayTeamId { get; set; }
    public string? AwayTeamName { get; set; }
    public string? AwayTeamTla { get; set; }
    public int? HomeScore { get; set; }
    public int? AwayScore { get; set; }
    public string? Winner { get; set; }
}

public sealed class TournamentStandingResponse
{
    public int Position { get; set; }
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string TeamTla { get; set; } = string.Empty;
    public int PlayedGames { get; set; }
    public int Won { get; set; }
    public int Draw { get; set; }
    public int Lost { get; set; }
    public int Points { get; set; }
    public int GoalsFor { get; set; }
    public int GoalsAgainst { get; set; }
    public int GoalDifference { get; set; }
}

public sealed class ExternalImportPayload
{
    public List<TeamSeed> Teams { get; set; } = new();
    public List<PlayerSeed> Players { get; set; } = new();
    public List<MatchSeed> Matches { get; set; } = new();
    public List<MetricSeed> Metrics { get; set; } = new();
    public bool FromCache { get; set; }
    public DateTime? SourceFetchedAtUtc { get; set; }
    public string? CompetitionCode { get; set; }
    public int? Season { get; set; }
}

public sealed class TeamSeed
{
    public string Name { get; set; } = string.Empty;
    public string ShortCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string CoachName { get; set; } = string.Empty;
    public string? CrestUrl { get; set; }
}

public sealed class PlayerSeed
{
    public string FullName { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public int ShirtNumber { get; set; }
    public DateOnly BirthDate { get; set; }
    public string TeamShortCode { get; set; } = string.Empty;
    public long? SofaScorePlayerId { get; set; }
    public string? Nationality { get; set; }
    public int? HeightCm { get; set; }
    public string? PreferredFoot { get; set; }
}

public sealed class MatchSeed
{
    public string HomeTeamShortCode { get; set; } = string.Empty;
    public string AwayTeamShortCode { get; set; } = string.Empty;
    public DateTime MatchDateUtc { get; set; }
    public string Competition { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public int? HomeScore { get; set; }
    public int? AwayScore { get; set; }
}

public sealed class MetricSeed
{
    public string Name { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public string Unit { get; set; } = string.Empty;
    public MetricScope Scope { get; set; }
    public string? TeamShortCode { get; set; }
    public string? PlayerName { get; set; }
    public DateTime RecordedAtUtc { get; set; }
}
