using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.Api.Migrations;

/// <inheritdoc />
public partial class _20261230140318_ServiceManagementImport : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "ImportBatchId",
            table: "Services",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SourceMetadataJson",
            table: "Services",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "SourceRecordId",
            table: "Services",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SourceSystem",
            table: "Services",
            type: "nvarchar(80)",
            maxLength: 80,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<Guid>(
            name: "ImportBatchId",
            table: "ServiceCategories",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SourceMetadataJson",
            table: "ServiceCategories",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");

        migrationBuilder.CreateTable(
            name: "ServiceImportBatches",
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
                CommitRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                SelectionJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ImportedCount = table.Column<int>(type: "int", nullable: false),
                CategoriesCreated = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ServiceImportBatches", x => x.Id);
                table.UniqueConstraint("AK_ServiceImportBatches_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_ServiceImportBatches_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Services_BranchId_ImportBatchId",
            table: "Services",
            columns: new[] { "BranchId", "ImportBatchId" });

        migrationBuilder.CreateIndex(
            name: "IX_Services_BranchId_SourceSystem_SourceRecordId",
            table: "Services",
            columns: new[] { "BranchId", "SourceSystem", "SourceRecordId" },
            unique: true,
            filter: "[SourceRecordId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ServiceCategories_BranchId_ImportBatchId",
            table: "ServiceCategories",
            columns: new[] { "BranchId", "ImportBatchId" });

        migrationBuilder.CreateIndex(
            name: "IX_ServiceImportBatches_BranchId_CommitRequestId",
            table: "ServiceImportBatches",
            columns: new[] { "BranchId", "CommitRequestId" },
            unique: true,
            filter: "[CommitRequestId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ServiceImportBatches_BranchId_IsActive",
            table: "ServiceImportBatches",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.AddForeignKey(
            name: "FK_ServiceCategories_ServiceImportBatches_BranchId_ImportBatchId",
            table: "ServiceCategories",
            columns: new[] { "BranchId", "ImportBatchId" },
            principalTable: "ServiceImportBatches",
            principalColumns: new[] { "BranchId", "Id" },
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Services_ServiceImportBatches_BranchId_ImportBatchId",
            table: "Services",
            columns: new[] { "BranchId", "ImportBatchId" },
            principalTable: "ServiceImportBatches",
            principalColumns: new[] { "BranchId", "Id" },
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ServiceCategories_ServiceImportBatches_BranchId_ImportBatchId",
            table: "ServiceCategories");

        migrationBuilder.DropForeignKey(
            name: "FK_Services_ServiceImportBatches_BranchId_ImportBatchId",
            table: "Services");

        migrationBuilder.DropTable(
            name: "ServiceImportBatches");

        migrationBuilder.DropIndex(
            name: "IX_Services_BranchId_ImportBatchId",
            table: "Services");

        migrationBuilder.DropIndex(
            name: "IX_Services_BranchId_SourceSystem_SourceRecordId",
            table: "Services");

        migrationBuilder.DropIndex(
            name: "IX_ServiceCategories_BranchId_ImportBatchId",
            table: "ServiceCategories");

        migrationBuilder.DropColumn(
            name: "ImportBatchId",
            table: "Services");

        migrationBuilder.DropColumn(
            name: "SourceMetadataJson",
            table: "Services");

        migrationBuilder.DropColumn(
            name: "SourceRecordId",
            table: "Services");

        migrationBuilder.DropColumn(
            name: "SourceSystem",
            table: "Services");

        migrationBuilder.DropColumn(
            name: "ImportBatchId",
            table: "ServiceCategories");

        migrationBuilder.DropColumn(
            name: "SourceMetadataJson",
            table: "ServiceCategories");
    }
}
