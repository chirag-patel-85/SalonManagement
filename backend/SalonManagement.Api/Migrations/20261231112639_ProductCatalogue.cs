using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.Api.Migrations;

/// <inheritdoc />
public partial class _20261231112639_ProductCatalogue : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Barcode",
            table: "StockProducts",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<long>(
            name: "MrpMinor",
            table: "StockProducts",
            type: "bigint",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "NormalizedBarcode",
            table: "StockProducts",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "RewardPoints",
            table: "StockProducts",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "SourceMetadataJson",
            table: "StockProducts",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "{}");

        migrationBuilder.AddColumn<string>(
            name: "SourceRecordId",
            table: "StockProducts",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SourceSystem",
            table: "StockProducts",
            type: "nvarchar(80)",
            maxLength: 80,
            nullable: false,
            defaultValue: "salon-workspace");

        migrationBuilder.CreateTable(
            name: "ProductImportBatches",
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
                table.PrimaryKey("PK_ProductImportBatches", x => x.Id);
                table.UniqueConstraint("AK_ProductImportBatches_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_ProductImportBatches_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StockProducts_BranchId_NormalizedBarcode",
            table: "StockProducts",
            columns: new[] { "BranchId", "NormalizedBarcode" },
            unique: true,
            filter: "[NormalizedBarcode] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_StockProducts_BranchId_SourceSystem_SourceRecordId",
            table: "StockProducts",
            columns: new[] { "BranchId", "SourceSystem", "SourceRecordId" },
            unique: true,
            filter: "[SourceRecordId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ProductImportBatches_BranchId_IsActive",
            table: "ProductImportBatches",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_ProductImportBatches_BranchId_RequestId",
            table: "ProductImportBatches",
            columns: new[] { "BranchId", "RequestId" },
            unique: true,
            filter: "[RequestId] IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ProductImportBatches");

        migrationBuilder.DropIndex(
            name: "IX_StockProducts_BranchId_NormalizedBarcode",
            table: "StockProducts");

        migrationBuilder.DropIndex(
            name: "IX_StockProducts_BranchId_SourceSystem_SourceRecordId",
            table: "StockProducts");

        migrationBuilder.DropColumn(
            name: "Barcode",
            table: "StockProducts");

        migrationBuilder.DropColumn(
            name: "MrpMinor",
            table: "StockProducts");

        migrationBuilder.DropColumn(
            name: "NormalizedBarcode",
            table: "StockProducts");

        migrationBuilder.DropColumn(
            name: "RewardPoints",
            table: "StockProducts");

        migrationBuilder.DropColumn(
            name: "SourceMetadataJson",
            table: "StockProducts");

        migrationBuilder.DropColumn(
            name: "SourceRecordId",
            table: "StockProducts");

        migrationBuilder.DropColumn(
            name: "SourceSystem",
            table: "StockProducts");
    }
}
