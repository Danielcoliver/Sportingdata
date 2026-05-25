using Microsoft.EntityFrameworkCore;
using SportingData.Application.Abstractions;
using SportingData.Domain.Entities;
using SportingData.Domain.Enums;

namespace SportingData.Infrastructure.Persistence;

public sealed class DatabaseSeeder(
    SportingDataDbContext dbContext,
    IPasswordService passwordService)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await dbContext.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var admin = new User
        {
            FullName = "SportingData Admin",
            Email = "admin@sportingdata.local",
            Role = UserRole.Administrator
        };
        admin.PasswordHash = passwordService.HashPassword(admin, "SportingData123!");

        await dbContext.Users.AddAsync(admin, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
