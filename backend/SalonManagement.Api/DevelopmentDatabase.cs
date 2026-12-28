using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SalonManagement.Infrastructure;

namespace SalonManagement.Api;

public static class DevelopmentDatabase
{
    public static async Task UpgradeSqliteAsync(SalonDbContext db)
    {
        // Phase 1 used EnsureCreated. Adopt only its recognizable schema, then let provider-specific
        // migrations upgrade it transactionally. Existing user, session and branch data is retained.
        await db.Database.OpenConnectionAsync();
        try
        {
            var connection = db.Database.GetDbConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='__EFMigrationsHistory'";
            var hasHistory = Convert.ToInt32(await command.ExecuteScalarAsync()) > 0;
            command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='AspNetUsers'";
            var hasLegacyUsers = Convert.ToInt32(await command.ExecuteScalarAsync()) > 0;
            if (!hasHistory && hasLegacyUsers)
            {
                foreach (var table in new[] { "Branches", "UserBranches", "WorkspaceSessions", "AuditEvents", "AspNetRoles", "AspNetUserRoles" })
                {
                    command.CommandText = $"SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='{table}'";
                    if (Convert.ToInt32(await command.ExecuteScalarAsync()) != 1)
                        throw new InvalidOperationException("Unrecognized legacy database. Back it up and review its schema before upgrading.");
                }
                command.CommandText = "SELECT COUNT(*) FROM pragma_table_info('Branches') WHERE name='ScheduleRevision'";
                if (Convert.ToInt32(await command.ExecuteScalarAsync()) != 0)
                    throw new InvalidOperationException("This database has operational columns but no migration history. Restore its migration history before upgrading.");
                var baseline = db.Database.GetMigrations().First();
                var history = db.GetService<IHistoryRepository>();
                await using var transaction = await db.Database.BeginTransactionAsync();
                await db.Database.ExecuteSqlRawAsync(history.GetCreateIfNotExistsScript());
                await db.Database.ExecuteSqlRawAsync(history.GetInsertScript(new HistoryRow(baseline, "11.0.1")));
                await transaction.CommitAsync();
            }
        }
        finally { await db.Database.CloseConnectionAsync(); }
        await db.Database.MigrateAsync();
    }
}
