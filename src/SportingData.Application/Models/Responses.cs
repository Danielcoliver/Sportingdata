using SportingData.Domain.Enums;

namespace SportingData.Application.Models;

public sealed class AuthResponse
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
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
}

public sealed class PlayerResponse
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public int ShirtNumber { get; set; }
    public DateOnly BirthDate { get; set; }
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
    public int HomeScore { get; set; }
    public int AwayScore { get; set; }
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
}

public sealed class ExternalImportPayload
{
    public List<TeamSeed> Teams { get; set; } = new();
    public List<PlayerSeed> Players { get; set; } = new();
    public List<MatchSeed> Matches { get; set; } = new();
    public List<MetricSeed> Metrics { get; set; } = new();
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
}

public sealed class MatchSeed
{
    public string HomeTeamShortCode { get; set; } = string.Empty;
    public string AwayTeamShortCode { get; set; } = string.Empty;
    public DateTime MatchDateUtc { get; set; }
    public string Competition { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public int HomeScore { get; set; }
    public int AwayScore { get; set; }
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
