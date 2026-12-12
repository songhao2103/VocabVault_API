
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VocabVault.Application.Interfaces;
using VocabVault.Domain.Aggregates.User;
using VocabVault.Domain.Common.ValueObjects;

namespace VocabVault.Infrastructure.Persistence.Seeder;

public static class DbSeeder
{
    public static async Task SeedUserAsync(
        ApplicationDbContext dbContext,
        IOptions<AdminUserOption> config,
        IPasswordHasher passwordHasher)
    {
        var adminConfig = config.Value;

        var existingUser = await dbContext.Users
            .AnyAsync(x => x.Email == adminConfig.Email);

        if (existingUser)
            return;

        var passwordHash = passwordHasher.Hash(adminConfig.Password);

        var admin = new User(
            Email.Create(adminConfig.Email),
            passwordHash,
            null,
            adminConfig.Name,
            null
        );

        dbContext.Users.Add(admin);

        await dbContext.SaveChangesAsync();
    }
}
