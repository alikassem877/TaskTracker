
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TaskTracker.Data;
using TaskTracker.Models;

namespace TaskTracker.Services;

public class AdminSeeder(
    AppDbContext context,
    IConfiguration configuration,
    ILogger<AdminSeeder> logger)
{
    private readonly PasswordHasher<User> passwordHasher = new();

    public async Task SeedAsync(
        CancellationToken cancellationToken = default)
    {
        var email = configuration["AdminSeed:Email"];
        var password = configuration["AdminSeed:Password"];

        if (string.IsNullOrWhiteSpace(email) &&
            string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password) ||
            password.Length < 8)
        {
            throw new InvalidOperationException(
                "AdminSeed requires a valid email and a password of at least 8 characters.");
        }

        email = email.Trim().ToLowerInvariant();

        var existingUser = await context.Users
            .FirstOrDefaultAsync(
                user => user.Email == email,
                cancellationToken);

        if (existingUser is not null)
        {
            logger.LogWarning(
                "Admin seeding skipped because an account with the configured email already exists.");

            return;
        }

        var admin = new User
        {
            Email = email,
            PasswordHash = string.Empty,
            Role = "Admin"
        };

        admin.PasswordHash =
            passwordHasher.HashPassword(admin, password);

        context.Users.Add(admin);

        await context.SaveChangesAsync(cancellationToken);
    }
}
