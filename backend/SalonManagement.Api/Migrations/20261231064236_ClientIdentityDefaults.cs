using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.Api.Migrations;

/// <inheritdoc />
public partial class _20261231064236_ClientIdentityDefaults : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE [Clients] SET [ClientCode] = 'CL-' + LOWER(REPLACE(CONVERT(varchar(36), [Id]), '-', '')) WHERE [ClientCode] = '';");
        migrationBuilder.Sql("UPDATE [Clients] SET [InviteCode] = 'IN-' + LOWER(REPLACE(CONVERT(varchar(36), [Id]), '-', '')) WHERE [InviteCode] = '';");

    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {

    }
}
