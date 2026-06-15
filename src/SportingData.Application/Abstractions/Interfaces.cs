using SportingData.Application.Models;
using SportingData.Domain.Entities;
using SportingData.Domain.Enums;

namespace SportingData.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
}

public interface ITeamRepository
{
    Task<List<Team>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Team?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(string name, Guid? ignoreId = null, CancellationToken cancellationToken = default);
    Task<bool> ExistsByShortCodeAsync(string shortCode, Guid? ignoreId = null, CancellationToken cancellationToken = default);
    Task AddAsync(Team team, CancellationToken cancellationToken = default);
}

public interface IPlayerRepository
{
    Task<List<Player>> GetAllAsync(Guid? teamId, CancellationToken cancellationToken = default);
    Task<Player?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Player player, CancellationToken cancellationToken = default);
}

public interface IMatchRepository
{
    Task<List<Match>> GetAllAsync(MatchFilter filter, CancellationToken cancellationToken = default);
    Task<Match?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsDuplicateAsync(Guid homeTeamId, Guid awayTeamId, DateTime matchDateUtc, Guid? ignoreId = null, CancellationToken cancellationToken = default);
    Task AddAsync(Match match, CancellationToken cancellationToken = default);
}

public interface IMetricRepository
{
    Task<List<Metric>> GetAllAsync(MetricFilter filter, CancellationToken cancellationToken = default);
    Task<Metric?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Metric metric, CancellationToken cancellationToken = default);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default);
}

public interface IPasswordService
{
    string HashPassword(User user, string password);
    bool VerifyPassword(User user, string hashedPassword, string password);
}

public interface IJwtTokenService
{
    string GenerateToken(User user);
}

public interface IExternalSportsDataService
{
    Task<ExternalImportPayload> FetchAsync(
        bool useSampleData,
        CancellationToken cancellationToken = default,
        string? competitionCode = null,
        int? season = null);

    Task<TournamentDataResponse> GetTournamentAsync(
        string competitionCode,
        int season,
        CancellationToken cancellationToken = default);
}

public interface IPlayerProfileEnrichmentService
{
    Task<int> EnrichAsync(
        ExternalImportPayload payload,
        CancellationToken cancellationToken = default);
}

public interface IExternalMetricDataService
{
    Task<ExternalMetricSyncPayload> FetchAsync(
        ExternalMetricSyncRequest request,
        CancellationToken cancellationToken = default);
}

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}

public interface ITeamService
{
    Task<IReadOnlyCollection<TeamResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<TeamResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TeamResponse> CreateAsync(TeamRequest request, CancellationToken cancellationToken = default);
    Task<TeamResponse> UpdateAsync(Guid id, TeamRequest request, CancellationToken cancellationToken = default);
    Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IPlayerService
{
    Task<IReadOnlyCollection<PlayerResponse>> GetAllAsync(Guid? teamId, CancellationToken cancellationToken = default);
    Task<PlayerResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PlayerResponse> CreateAsync(PlayerRequest request, CancellationToken cancellationToken = default);
    Task<PlayerResponse> UpdateAsync(Guid id, PlayerRequest request, CancellationToken cancellationToken = default);
    Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IMatchService
{
    Task<IReadOnlyCollection<MatchResponse>> GetAllAsync(MatchFilter filter, CancellationToken cancellationToken = default);
    Task<MatchResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<MatchResponse> CreateAsync(MatchRequest request, CancellationToken cancellationToken = default);
    Task<MatchResponse> UpdateAsync(Guid id, MatchRequest request, CancellationToken cancellationToken = default);
    Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IMetricService
{
    Task<IReadOnlyCollection<MetricResponse>> GetAllAsync(MetricFilter filter, CancellationToken cancellationToken = default);
    Task<MetricResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<MetricResponse> CreateAsync(MetricRequest request, CancellationToken cancellationToken = default);
    Task<MetricResponse> UpdateAsync(Guid id, MetricRequest request, CancellationToken cancellationToken = default);
    Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IImportService
{
    Task<ImportSummaryResponse> ImportAsync(
        bool useSampleData,
        CancellationToken cancellationToken = default,
        string? competitionCode = null,
        int? season = null);
}

public interface IMetricSyncService
{
    Task<MetricSyncResponse> SyncAsync(
        MetricSyncRequest request,
        CancellationToken cancellationToken = default);
}
