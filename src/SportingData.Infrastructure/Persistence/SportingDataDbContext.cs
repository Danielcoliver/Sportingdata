using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;
using SportingData.Application.Abstractions;
using SportingData.Domain.Entities;

namespace SportingData.Infrastructure.Persistence;

public sealed class SportingDataDbContext(DbContextOptions<SportingDataDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<Metric> Metrics => Set<Metric>();
    public DbSet<ExternalImportSnapshot> ExternalImportSnapshots => Set<ExternalImportSnapshot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(150).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => x.Email)
                .IsUnique()
                .HasFilter("\"IsArchived\" = false");
            entity.HasQueryFilter(x => !x.IsArchived);
        });

        modelBuilder.Entity<Team>(entity =>
        {
            entity.ToTable("teams");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.ShortCode).HasMaxLength(10).IsRequired();
            entity.Property(x => x.Country).HasMaxLength(80).IsRequired();
            entity.Property(x => x.CoachName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.CrestUrl).HasMaxLength(512);
            entity.HasIndex(x => x.SofaScoreTeamId);
            entity.HasIndex(x => x.Name)
                .IsUnique()
                .HasFilter("\"IsArchived\" = false");
            entity.HasIndex(x => x.ShortCode)
                .IsUnique()
                .HasFilter("\"IsArchived\" = false");
            entity.HasQueryFilter(x => !x.IsArchived);
        });

        modelBuilder.Entity<Player>(entity =>
        {
            entity.ToTable("players");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Position).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Nationality).HasMaxLength(80);
            entity.Property(x => x.PreferredFoot).HasMaxLength(20);
            entity.HasIndex(x => x.SofaScorePlayerId);
            entity.HasOne(x => x.Team)
                .WithMany(x => x.Players)
                .HasForeignKey(x => x.TeamId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => !x.IsArchived);
        });

        modelBuilder.Entity<Match>(entity =>
        {
            entity.ToTable("matches");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Competition).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Venue).HasMaxLength(120).IsRequired();
            entity.HasIndex(x => new { x.HomeTeamId, x.AwayTeamId, x.MatchDateUtc })
                .IsUnique()
                .HasFilter("\"IsArchived\" = false");
            entity.HasIndex(x => x.SofaScoreEventId);
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_matches_score_pair",
                "(\"HomeScore\" IS NULL AND \"AwayScore\" IS NULL) OR (\"HomeScore\" IS NOT NULL AND \"AwayScore\" IS NOT NULL)"));
            entity.HasOne(x => x.HomeTeam)
                .WithMany(x => x.HomeMatches)
                .HasForeignKey(x => x.HomeTeamId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.AwayTeam)
                .WithMany(x => x.AwayMatches)
                .HasForeignKey(x => x.AwayTeamId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => !x.IsArchived);
        });

        modelBuilder.Entity<Metric>(entity =>
        {
            entity.ToTable("metrics", table => table.HasCheckConstraint(
                "CK_metrics_scope_reference",
                "(\"Scope\" = 1 AND \"PlayerId\" IS NOT NULL AND \"TeamId\" IS NULL) OR " +
                "(\"Scope\" = 2 AND \"PlayerId\" IS NULL AND \"TeamId\" IS NOT NULL) OR " +
                "(\"Scope\" = 3 AND \"PlayerId\" IS NULL AND \"TeamId\" IS NULL AND \"MatchId\" IS NOT NULL)"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Unit).HasMaxLength(50).IsRequired();
            entity.HasOne(x => x.Player)
                .WithMany(x => x.Metrics)
                .HasForeignKey(x => x.PlayerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Team)
                .WithMany()
                .HasForeignKey(x => x.TeamId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Match)
                .WithMany(x => x.Metrics)
                .HasForeignKey(x => x.MatchId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => !x.IsArchived);
        });

        modelBuilder.Entity<ExternalImportSnapshot>(entity =>
        {
            entity.ToTable("external_import_snapshots");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.CacheKey).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Provider).HasMaxLength(80).IsRequired();
            entity.Property(x => x.PayloadJson).HasColumnType("text").IsRequired();
            entity.HasIndex(x => x.CacheKey).IsUnique();
            entity.HasIndex(x => x.ExpiresAtUtc);
        });

        base.OnModelCreating(modelBuilder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker.Entries()
            .Where(entry => entry.Entity is not null &&
                            (entry.State == EntityState.Modified || entry.State == EntityState.Added));

        foreach (var entry in entries)
        {
            if (entry.Entity is not Domain.Common.AuditableEntity auditable)
            {
                continue;
            }

            auditable.UpdatedAtUtc = DateTime.UtcNow;
            if (entry.State == EntityState.Added)
            {
                auditable.CreatedAtUtc = DateTime.UtcNow;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        if (!Database.IsRelational())
        {
            return await operation(cancellationToken);
        }

        var strategy = Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction transaction = await Database.BeginTransactionAsync(cancellationToken);
            var result = await operation(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        });
    }
}
