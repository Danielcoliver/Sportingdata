using Microsoft.EntityFrameworkCore;
using SportingData.Application.Abstractions;
using SportingData.Application.Models;
using SportingData.Domain.Entities;

namespace SportingData.Infrastructure.Persistence;

public sealed class UserRepository(SportingDataDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return dbContext.Users.FirstOrDefaultAsync(x => x.Email == email, cancellationToken);
    }

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return dbContext.Users.AnyAsync(x => x.Email == email, cancellationToken);
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        return dbContext.Users.AddAsync(user, cancellationToken).AsTask();
    }
}

public sealed class TeamRepository(SportingDataDbContext dbContext) : ITeamRepository
{
    public Task<List<Team>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.Teams.OrderBy(x => x.Name).ToListAsync(cancellationToken);
    }

    public Task<Team?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.Teams.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<bool> ExistsByNameAsync(string name, Guid? ignoreId = null, CancellationToken cancellationToken = default)
    {
        return dbContext.Teams.AnyAsync(
            x => x.Name == name && (ignoreId == null || x.Id != ignoreId.Value),
            cancellationToken);
    }

    public Task<bool> ExistsByShortCodeAsync(string shortCode, Guid? ignoreId = null, CancellationToken cancellationToken = default)
    {
        return dbContext.Teams.AnyAsync(
            x => x.ShortCode == shortCode && (ignoreId == null || x.Id != ignoreId.Value),
            cancellationToken);
    }

    public Task AddAsync(Team team, CancellationToken cancellationToken = default)
    {
        return dbContext.Teams.AddAsync(team, cancellationToken).AsTask();
    }
}

public sealed class PlayerRepository(SportingDataDbContext dbContext) : IPlayerRepository
{
    public Task<List<Player>> GetAllAsync(Guid? teamId, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Players
            .Include(x => x.Team)
            .AsQueryable();

        if (teamId.HasValue)
        {
            query = query.Where(x => x.TeamId == teamId.Value);
        }

        return query.OrderBy(x => x.FullName).ToListAsync(cancellationToken);
    }

    public Task<Player?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.Players
            .Include(x => x.Team)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task AddAsync(Player player, CancellationToken cancellationToken = default)
    {
        return dbContext.Players.AddAsync(player, cancellationToken).AsTask();
    }
}

public sealed class MatchRepository(SportingDataDbContext dbContext) : IMatchRepository
{
    public Task<List<Match>> GetAllAsync(MatchFilter filter, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Matches
            .Include(x => x.HomeTeam)
            .Include(x => x.AwayTeam)
            .AsQueryable();

        if (filter.TeamId.HasValue)
        {
            query = query.Where(x => x.HomeTeamId == filter.TeamId.Value || x.AwayTeamId == filter.TeamId.Value);
        }

        if (filter.FromUtc.HasValue)
        {
            query = query.Where(x => x.MatchDateUtc >= filter.FromUtc.Value);
        }

        if (filter.ToUtc.HasValue)
        {
            query = query.Where(x => x.MatchDateUtc <= filter.ToUtc.Value);
        }

        return query.OrderByDescending(x => x.MatchDateUtc).ToListAsync(cancellationToken);
    }

    public Task<Match?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.Matches
            .Include(x => x.HomeTeam)
            .Include(x => x.AwayTeam)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<bool> ExistsDuplicateAsync(
        Guid homeTeamId,
        Guid awayTeamId,
        DateTime matchDateUtc,
        Guid? ignoreId = null,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Matches.AnyAsync(
            x => x.HomeTeamId == homeTeamId &&
                 x.AwayTeamId == awayTeamId &&
                 x.MatchDateUtc == matchDateUtc &&
                 (ignoreId == null || x.Id != ignoreId.Value),
            cancellationToken);
    }

    public Task AddAsync(Match match, CancellationToken cancellationToken = default)
    {
        return dbContext.Matches.AddAsync(match, cancellationToken).AsTask();
    }
}

public sealed class MetricRepository(SportingDataDbContext dbContext) : IMetricRepository
{
    public Task<List<Metric>> GetAllAsync(MetricFilter filter, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Metrics.AsQueryable();

        if (filter.PlayerId.HasValue)
        {
            query = query.Where(x => x.PlayerId == filter.PlayerId.Value);
        }

        if (filter.TeamId.HasValue)
        {
            query = query.Where(x => x.TeamId == filter.TeamId.Value);
        }

        if (filter.MatchId.HasValue)
        {
            query = query.Where(x => x.MatchId == filter.MatchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Name))
        {
            query = query.Where(x => x.Name.ToLower().Contains(filter.Name.Trim().ToLower()));
        }

        return query.OrderByDescending(x => x.RecordedAtUtc).ToListAsync(cancellationToken);
    }

    public Task<Metric?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.Metrics.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task AddAsync(Metric metric, CancellationToken cancellationToken = default)
    {
        return dbContext.Metrics.AddAsync(metric, cancellationToken).AsTask();
    }
}
