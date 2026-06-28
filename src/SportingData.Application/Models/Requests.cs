using System.ComponentModel.DataAnnotations;
using SportingData.Domain.Enums;

namespace SportingData.Application.Models;

public sealed class RegisterRequest
{
    [Required, MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; } = UserRole.Analyst;
}

public sealed class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    public bool RememberSession { get; set; }
}

public sealed class TeamRequest
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(10)]
    public string ShortCode { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string Country { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string CoachName { get; set; } = string.Empty;
}

public sealed class PlayerRequest
{
    [Required, MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string Position { get; set; } = string.Empty;

    [Range(1, 99)]
    public int ShirtNumber { get; set; }

    [Required]
    public DateOnly BirthDate { get; set; }

    [Required]
    public Guid TeamId { get; set; }
}

public sealed class MatchRequest
{
    [Required]
    public Guid HomeTeamId { get; set; }

    [Required]
    public Guid AwayTeamId { get; set; }

    [Required]
    public DateTime MatchDateUtc { get; set; }

    [Required, MaxLength(120)]
    public string Competition { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string Venue { get; set; } = string.Empty;

    [Range(0, 99)]
    public int? HomeScore { get; set; }

    [Range(0, 99)]
    public int? AwayScore { get; set; }
}

public sealed class MetricRequest
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 100000)]
    public decimal Value { get; set; }

    [Required, MaxLength(50)]
    public string Unit { get; set; } = string.Empty;

    [Required]
    public MetricScope Scope { get; set; }

    public Guid? PlayerId { get; set; }
    public Guid? TeamId { get; set; }
    public Guid? MatchId { get; set; }

    [Required]
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class MatchFilter
{
    public Guid? TeamId { get; set; }
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
}

public sealed class MetricFilter
{
    public Guid? PlayerId { get; set; }
    public Guid? TeamId { get; set; }
    public Guid? MatchId { get; set; }
    public string? Name { get; set; }
}

public sealed class RealImportRequest
{
    [Required, MaxLength(10)]
    public string CompetitionCode { get; set; } = string.Empty;

    [Range(1900, 2100)]
    public int Season { get; set; }
}

public sealed class MetricSyncRequest
{
    [Required]
    public Guid TeamId { get; set; }

    [Range(0, 10)]
    public int MaxMatches { get; set; } = 5;

    public bool IncludeOverall { get; set; } = true;
    public bool IncludeMatches { get; set; } = true;
}
