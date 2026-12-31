using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.Api.Migrations;

/// <inheritdoc />
public partial class _20261230143241_PackageCatalogue : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ServicePackages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                NormalizedName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                DurationDays = table.Column<int>(type: "int", nullable: false),
                ValidUntil = table.Column<DateOnly>(type: "date", nullable: false),
                Price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false)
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
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                PackageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Position = table.Column<int>(type: "int", nullable: false),
                ServiceName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                CategoryName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Quantity = table.Column<int>(type: "int", nullable: false),
                UnitPrice = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false)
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
            unique: true,
            filter: "[PackageId] IS NOT NULL AND [Position] IS NOT NULL");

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
            unique: true,
            filter: "[NormalizedName] IS NOT NULL");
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
