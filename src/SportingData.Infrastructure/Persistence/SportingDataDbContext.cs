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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(150).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => x.Email).IsUnique();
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
            entity.HasIndex(x => x.Name).IsUnique();
            entity.HasIndex(x => x.ShortCode).IsUnique();
            entity.HasQueryFilter(x => !x.IsArchived);
        });

        modelBuilder.Entity<Player>(entity =>
        {
            entity.ToTable("players");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Position).HasMaxLength(80).IsRequired();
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
            entity.HasIndex(x => new { x.HomeTeamId, x.AwayTeamId, x.MatchDateUtc }).IsUnique();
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
            entity.ToTable("metrics");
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
}
