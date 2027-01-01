using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.SqliteMigrations.Migrations;

/// <inheritdoc />
public partial class _20270101034029_VendorDirectory : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Address",
            table: "ProductVendors",
            type: "TEXT",
            maxLength: 1000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "CompanyDetails",
            table: "ProductVendors",
            type: "TEXT",
            maxLength: 4000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "Email",
            table: "ProductVendors",
            type: "TEXT",
            maxLength: 254,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "SourceMetadataJson",
            table: "ProductVendors",
            type: "TEXT",
            nullable: false,
            defaultValue: "{}");

        migrationBuilder.AddColumn<string>(
            name: "SourceRecordId",
            table: "ProductVendors",
            type: "TEXT",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SourceSystem",
            table: "ProductVendors",
            type: "TEXT",
            maxLength: 80,
            nullable: false,
            defaultValue: "salon-workspace");

        migrationBuilder.CreateTable(
            name: "VendorImportBatches",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                FileName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                UserId = table.Column<string>(type: "TEXT", maxLength: 450, nullable: false),
                RowsJson = table.Column<string>(type: "TEXT", nullable: false),
                CommittedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                SelectionJson = table.Column<string>(type: "TEXT", nullable: false),
                RequestId = table.Column<Guid>(type: "TEXT", nullable: true),
                SavedCount = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_VendorImportBatches", x => x.Id);
                table.UniqueConstraint("AK_VendorImportBatches_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_VendorImportBatches_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ProductVendors_BranchId_SourceSystem_SourceRecordId",
            table: "ProductVendors",
            columns: new[] { "BranchId", "SourceSystem", "SourceRecordId" },
            unique: true,
            filter: "[SourceRecordId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_VendorImportBatches_BranchId_IsActive",
            table: "VendorImportBatches",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_VendorImportBatches_BranchId_RequestId",
            table: "VendorImportBatches",
            columns: new[] { "BranchId", "RequestId" },
            unique: true,
            filter: "[RequestId] IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "VendorImportBatches");

        migrationBuilder.DropIndex(
            name: "IX_ProductVendors_BranchId_SourceSystem_SourceRecordId",
            table: "ProductVendors");

        migrationBuilder.DropColumn(
            name: "Address",
            table: "ProductVendors");

        migrationBuilder.DropColumn(
            name: "CompanyDetails",
            table: "ProductVendors");

        migrationBuilder.DropColumn(
            name: "Email",
            table: "ProductVendors");

        migrationBuilder.DropColumn(
            name: "SourceMetadataJson",
            table: "ProductVendors");

        migrationBuilder.DropColumn(
            name: "SourceRecordId",
            table: "ProductVendors");

        migrationBuilder.DropColumn(
            name: "SourceSystem",
            table: "ProductVendors");
    }
}
