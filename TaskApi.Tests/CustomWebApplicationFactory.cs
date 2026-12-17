
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Data;
using Testcontainers.PostgreSql;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly PostgreSqlContainer _database =
    new PostgreSqlBuilder("postgres:17-alpine")
            .WithDatabase("TaskTrackerTestDb")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

    public CustomWebApplicationFactory()
    {
        // Safe fallback for tests that do not start the PostgreSQL container.
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection",
            "Host=127.0.0.1;Port=1;Database=UnusedDb;Username=test;Password=test;Timeout=1");

        Environment.SetEnvironmentVariable(
            "Jwt__Key",
            Convert.ToBase64String(
                System.Text.Encoding.UTF8.GetBytes(
                    "TaskTrackerIntegrationTestJwtKey-32Bytes!!")));

        Environment.SetEnvironmentVariable(
            "Jwt__Issuer",
            "TaskTracker.Tests");

        Environment.SetEnvironmentVariable(
            "Jwt__Audience",
            "TaskTracker.Tests");

        Environment.SetEnvironmentVariable(
            "DOTNET_ENVIRONMENT",
            "Testing");

        Environment.SetEnvironmentVariable(
            "AllowedOrigins__0",
            "http://localhost:5173");
    }

    public async Task InitializeDatabaseAsync()
    {
        await _database.StartAsync();

        Environment.SetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection",
            _database.GetConnectionString());

        await using var scope = Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}
