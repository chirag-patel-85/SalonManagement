using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.Api.Migrations;

/// <inheritdoc />
public partial class _20270101045039_ProductConsumption : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "ConsumptionId",
            table: "StockMovements",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ConsumptionRevision",
            table: "StockMovements",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "ConsumptionImportBatches",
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
                RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                SelectionJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CommittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                ImportedCount = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ConsumptionImportBatches", x => x.Id);
                table.UniqueConstraint("AK_ConsumptionImportBatches_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_ConsumptionImportBatches_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ConsumptionSubmissions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                RecordIdsJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ConsumptionSubmissions", x => x.Id);
                table.UniqueConstraint("AK_ConsumptionSubmissions_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_ConsumptionSubmissions_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ProductConsumptions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProviderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                ProductName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                ProviderName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                ProviderCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                PackSize = table.Column<decimal>(type: "decimal(28,12)", precision: 28, scale: 12, nullable: false),
                Unit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Quantity = table.Column<decimal>(type: "decimal(28,12)", precision: 28, scale: 12, nullable: false),
                QuantityKind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                PackQuantity = table.Column<decimal>(type: "decimal(28,12)", precision: 28, scale: 12, nullable: false),
                ConsumedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                Remarks = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                AssignedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                RecordedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Revision = table.Column<int>(type: "int", nullable: false),
                ChangeReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                SourceSystem = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                SourceRecordId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                SourceMetadataJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ImportFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductConsumptions", x => x.Id);
                table.UniqueConstraint("AK_ProductConsumptions_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_ProductConsumptions_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ProductConsumptions_Employees_BranchId_ProviderId",
                    columns: x => new { x.BranchId, x.ProviderId },
                    principalTable: "Employees",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ProductConsumptions_StockProducts_BranchId_ProductId",
                    columns: x => new { x.BranchId, x.ProductId },
                    principalTable: "StockProducts",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ConsumptionChanges",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                ConsumptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Revision = table.Column<int>(type: "int", nullable: false),
                SnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ConsumptionChanges", x => x.Id);
                table.UniqueConstraint("AK_ConsumptionChanges_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_ConsumptionChanges_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ConsumptionChanges_ProductConsumptions_BranchId_ConsumptionId",
                    columns: x => new { x.BranchId, x.ConsumptionId },
                    principalTable: "ProductConsumptions",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_BranchId_ConsumptionId",
            table: "StockMovements",
            columns: new[] { "BranchId", "ConsumptionId" });

        migrationBuilder.CreateIndex(
            name: "IX_ConsumptionChanges_BranchId_ConsumptionId_Revision",
            table: "ConsumptionChanges",
            columns: new[] { "BranchId", "ConsumptionId", "Revision" },
            unique: true,
            filter: "[ConsumptionId] IS NOT NULL AND [Revision] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ConsumptionChanges_BranchId_IsActive",
            table: "ConsumptionChanges",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_ConsumptionImportBatches_BranchId_IsActive",
            table: "ConsumptionImportBatches",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_ConsumptionImportBatches_BranchId_RequestId",
            table: "ConsumptionImportBatches",
            columns: new[] { "BranchId", "RequestId" },
            unique: true,
            filter: "[RequestId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ConsumptionSubmissions_BranchId_IsActive",
            table: "ConsumptionSubmissions",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_ConsumptionSubmissions_BranchId_RequestId",
            table: "ConsumptionSubmissions",
            columns: new[] { "BranchId", "RequestId" },
            unique: true,
            filter: "[RequestId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ProductConsumptions_BranchId_ConsumedAtUtc",
            table: "ProductConsumptions",
            columns: new[] { "BranchId", "ConsumedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_ProductConsumptions_BranchId_IsActive",
            table: "ProductConsumptions",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_ProductConsumptions_BranchId_ProductId",
            table: "ProductConsumptions",
            columns: new[] { "BranchId", "ProductId" });

        migrationBuilder.CreateIndex(
            name: "IX_ProductConsumptions_BranchId_ProviderId",
            table: "ProductConsumptions",
            columns: new[] { "BranchId", "ProviderId" });

        migrationBuilder.CreateIndex(
            name: "IX_ProductConsumptions_BranchId_SourceSystem_SourceRecordId",
            table: "ProductConsumptions",
            columns: new[] { "BranchId", "SourceSystem", "SourceRecordId" },
            unique: true,
            filter: "[SourceRecordId] IS NOT NULL");

        migrationBuilder.AddForeignKey(
            name: "FK_StockMovements_ProductConsumptions_BranchId_ConsumptionId",
            table: "StockMovements",
            columns: new[] { "BranchId", "ConsumptionId" },
            principalTable: "ProductConsumptions",
            principalColumns: new[] { "BranchId", "Id" },
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_StockMovements_ProductConsumptions_BranchId_ConsumptionId",
            table: "StockMovements");

        migrationBuilder.DropTable(
            name: "ConsumptionChanges");

        migrationBuilder.DropTable(
            name: "ConsumptionImportBatches");

        migrationBuilder.DropTable(
            name: "ConsumptionSubmissions");

        migrationBuilder.DropTable(
            name: "ProductConsumptions");

        migrationBuilder.DropIndex(
            name: "IX_StockMovements_BranchId_ConsumptionId",
            table: "StockMovements");

        migrationBuilder.DropColumn(
            name: "ConsumptionId",
            table: "StockMovements");

        migrationBuilder.DropColumn(
            name: "ConsumptionRevision",
            table: "StockMovements");
    }
}
