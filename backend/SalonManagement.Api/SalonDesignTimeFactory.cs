using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SalonManagement.Infrastructure;

namespace SalonManagement.Api;

// Each database provider has its own migration assembly and model snapshot.
public sealed class SalonDesignTimeFactory : IDesignTimeDbContextFactory<SalonDbContext>
{
    public SalonDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SalonDbContext>();
        if (args.Contains("--sqlite")) options.UseSqlite("Data Source=design-time.db", sql => sql.MigrationsAssembly("SalonManagement.SqliteMigrations"));
        else options.UseSqlServer(Environment.GetEnvironmentVariable("SALON_MIGRATION_CONNECTION")
            ?? "Server=localhost;Database=SalonManagement;Integrated Security=true;Encrypt=true", sql => sql.MigrationsAssembly("SalonManagement.Api"));
        return new(options.Options);
    }
}
