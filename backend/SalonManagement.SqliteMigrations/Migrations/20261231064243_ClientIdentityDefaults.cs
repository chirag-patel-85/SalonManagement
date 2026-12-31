using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.SqliteMigrations.Migrations;

/// <inheritdoc />
public partial class _20261231064243_ClientIdentityDefaults : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE [Clients] SET [ClientCode] = 'CL-' || LOWER(REPLACE([Id], '-', '')) WHERE [ClientCode] = '';");
        migrationBuilder.Sql("UPDATE [Clients] SET [InviteCode] = 'IN-' || LOWER(REPLACE([Id], '-', '')) WHERE [InviteCode] = '';");

    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {

    }
}
