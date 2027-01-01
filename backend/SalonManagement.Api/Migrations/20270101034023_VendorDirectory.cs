using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.Api.Migrations;

/// <inheritdoc />
public partial class _20270101034023_VendorDirectory : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Address",
            table: "ProductVendors",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "CompanyDetails",
            table: "ProductVendors",
            type: "nvarchar(4000)",
            maxLength: 4000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "Email",
            table: "ProductVendors",
            type: "nvarchar(254)",
            maxLength: 254,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "SourceMetadataJson",
            table: "ProductVendors",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "{}");

        migrationBuilder.AddColumn<string>(
            name: "SourceRecordId",
            table: "ProductVendors",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SourceSystem",
            table: "ProductVendors",
            type: "nvarchar(80)",
            maxLength: 80,
            nullable: false,
            defaultValue: "salon-workspace");

        migrationBuilder.CreateTable(
            name: "VendorImportBatches",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                FileName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                RowsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CommittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                SelectionJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                SavedCount = table.Column<int>(type: "int", nullable: false)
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
