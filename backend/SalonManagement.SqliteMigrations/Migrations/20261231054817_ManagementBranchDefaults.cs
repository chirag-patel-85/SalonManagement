using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.SqliteMigrations.Migrations;

/// <inheritdoc />
public partial class _20261231054817_ManagementBranchDefaults : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Initialize columns introduced by ManagementModules on existing branches.
        // Keep any valid opening hours or salon names already saved by an operator.
        migrationBuilder.Sql("UPDATE [Branches] SET [StartMinute] = 480, [EndMinute] = 1200 WHERE [StartMinute] = 0 AND [EndMinute] = 0;");
        migrationBuilder.Sql("UPDATE [Branches] SET [SalonName] = 'Salon Workspace' WHERE LTRIM(RTRIM([SalonName])) = ''; ");

    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {

    }
}
