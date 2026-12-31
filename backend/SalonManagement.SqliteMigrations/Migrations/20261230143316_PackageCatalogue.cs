using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.SqliteMigrations.Migrations;

/// <inheritdoc />
public partial class _20261230143316_PackageCatalogue : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ServicePackages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                NormalizedName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                DurationDays = table.Column<int>(type: "INTEGER", nullable: false),
                ValidUntil = table.Column<DateOnly>(type: "TEXT", nullable: false),
                Price = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ServicePackages", x => x.Id);
                table.UniqueConstraint("AK_ServicePackages_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_ServicePackages_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PackageItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                PackageId = table.Column<Guid>(type: "TEXT", nullable: false),
                ServiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                Position = table.Column<int>(type: "INTEGER", nullable: false),
                ServiceName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                CategoryName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                CategoryId = table.Column<Guid>(type: "TEXT", nullable: false),
                Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                UnitPrice = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PackageItems", x => x.Id);
                table.UniqueConstraint("AK_PackageItems_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_PackageItems_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PackageItems_ServicePackages_BranchId_PackageId",
                    columns: x => new { x.BranchId, x.PackageId },
                    principalTable: "ServicePackages",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PackageItems_Services_BranchId_ServiceId",
                    columns: x => new { x.BranchId, x.ServiceId },
                    principalTable: "Services",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PackageItems_BranchId_IsActive",
            table: "PackageItems",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_PackageItems_BranchId_PackageId_Position",
            table: "PackageItems",
            columns: new[] { "BranchId", "PackageId", "Position" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PackageItems_BranchId_ServiceId",
            table: "PackageItems",
            columns: new[] { "BranchId", "ServiceId" });

        migrationBuilder.CreateIndex(
            name: "IX_ServicePackages_BranchId_IsActive",
            table: "ServicePackages",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_ServicePackages_BranchId_NormalizedName",
            table: "ServicePackages",
            columns: new[] { "BranchId", "NormalizedName" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PackageItems");

        migrationBuilder.DropTable(
            name: "ServicePackages");
    }
}
