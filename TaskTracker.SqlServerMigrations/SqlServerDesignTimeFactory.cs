using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using TaskTracker.Data;

namespace TaskTracker.SqlServerMigrations;

public class SqlServerDesignTimeFactory
    : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>();

        options.UseSqlServer(
            "Server=localhost,14333;Database=TaskTrackerSqlServerDb;User Id=sa;Password=DesignTimeOnly_123!;TrustServerCertificate=True",
            sql => sql.MigrationsAssembly(
                typeof(SqlServerDesignTimeFactory).Assembly.FullName));

        return new AppDbContext(options.Options);
    }
}