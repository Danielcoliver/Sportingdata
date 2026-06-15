using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SportingData.Application.Abstractions;
using SportingData.Domain.Entities;
using SportingData.Domain.Enums;

namespace SportingData.Infrastructure.Persistence;

public sealed class DemoAdministratorOptions
{
    public const string SectionName = "DemoAdministrator";
    public bool Enabled { get; set; }
    public string FullName { get; set; } = "SportingData Admin";
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public sealed class DatabaseSeeder(
    SportingDataDbContext dbContext,
    IPasswordService passwordService,
    IOptions<DemoAdministratorOptions> options)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var demoOptions = options.Value;
        if (!demoOptions.Enabled)
        {
            return;
        }

        if (await dbContext.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(demoOptions.Email) || demoOptions.Password.Length < 8)
        {
            throw new InvalidOperationException(
                "Demo administrator configuration requires a valid e-mail and a password with at least 8 characters.");
        }

        var admin = new User
        {
            FullName = demoOptions.FullName.Trim(),
            Email = demoOptions.Email.Trim().ToLowerInvariant(),
            Role = UserRole.Administrator
        };
        admin.PasswordHash = passwordService.HashPassword(admin, demoOptions.Password);

        await dbContext.Users.AddAsync(admin, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
