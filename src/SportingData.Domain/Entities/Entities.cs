using SportingData.Domain.Common;
using SportingData.Domain.Enums;

namespace SportingData.Domain.Entities;

public class User : AuditableEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Analyst;
}

public class Team : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string ShortCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string CoachName { get; set; } = string.Empty;
    public string? CrestUrl { get; set; }
    public long? SofaScoreTeamId { get; set; }
    public ICollection<Player> Players { get; set; } = new List<Player>();
    public ICollection<Match> HomeMatches { get; set; } = new List<Match>();
    public ICollection<Match> AwayMatches { get; set; } = new List<Match>();
}

public class Player : AuditableEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public int ShirtNumber { get; set; }
    public DateOnly BirthDate { get; set; }
    public long? SofaScorePlayerId { get; set; }
    public string? Nationality { get; set; }
    public int? HeightCm { get; set; }
    public string? PreferredFoot { get; set; }
    public Guid TeamId { get; set; }
    public Team? Team { get; set; }
    public ICollection<Metric> Metrics { get; set; } = new List<Metric>();
}

public class Match : AuditableEntity
{
    public Guid HomeTeamId { get; set; }
    public Team? HomeTeam { get; set; }
    public Guid AwayTeamId { get; set; }
    public Team? AwayTeam { get; set; }
    public DateTime MatchDateUtc { get; set; }
    public string Competition { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public int? HomeScore { get; set; }
    public int? AwayScore { get; set; }
    public long? SofaScoreEventId { get; set; }
    public ICollection<Metric> Metrics { get; set; } = new List<Metric>();
}

public class Metric : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public string Unit { get; set; } = string.Empty;
    public MetricScope Scope { get; set; } = MetricScope.Player;
    public Guid? PlayerId { get; set; }
    public Player? Player { get; set; }
    public Guid? TeamId { get; set; }
    public Team? Team { get; set; }
    public Guid? MatchId { get; set; }
    public Match? Match { get; set; }
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
}
