using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.Api.Migrations;

/// <inheritdoc />
public partial class _20261231104014_StockInventory : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<Guid>(
            name: "ServiceId",
            table: "InvoiceLines",
            type: "uniqueidentifier",
            nullable: true,
            oldClrType: typeof(Guid),
            oldType: "uniqueidentifier");

        migrationBuilder.AlterColumn<string>(
            name: "Description",
            table: "InvoiceLines",
            type: "nvarchar(300)",
            maxLength: 300,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(120)",
            oldMaxLength: 120);

        migrationBuilder.AddColumn<Guid>(
            name: "ProductId",
            table: "InvoiceLines",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "StockImportBatches",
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
                ImportedCount = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockImportBatches", x => x.Id);
                table.UniqueConstraint("AK_StockImportBatches_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_StockImportBatches_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "StockProducts",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                Name = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                NormalizedName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                PackSize = table.Column<decimal>(type: "decimal(19,6)", precision: 19, scale: 6, nullable: false),
                Unit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                SalePriceMinor = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockProducts", x => x.Id);
                table.UniqueConstraint("AK_StockProducts_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_StockProducts_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "StockLots",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                LotNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                ExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                OpeningMilliunits = table.Column<long>(type: "bigint", nullable: false),
                RemainingMilliunits = table.Column<long>(type: "bigint", nullable: false),
                PurchasePriceMinor = table.Column<long>(type: "bigint", nullable: true),
                SourceSystem = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                SourceId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                ImportFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                SourceMetadataJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockLots", x => x.Id);
                table.UniqueConstraint("AK_StockLots_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_StockLots_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StockLots_StockProducts_BranchId_ProductId",
                    columns: x => new { x.BranchId, x.ProductId },
                    principalTable: "StockProducts",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "StockMovements",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                LotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DeltaMilliunits = table.Column<long>(type: "bigint", nullable: false),
                Kind = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                Reference = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Party = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                InvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockMovements", x => x.Id);
                table.UniqueConstraint("AK_StockMovements_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_StockMovements_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StockMovements_Invoices_BranchId_InvoiceId",
                    columns: x => new { x.BranchId, x.InvoiceId },
                    principalTable: "Invoices",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StockMovements_StockLots_BranchId_LotId",
                    columns: x => new { x.BranchId, x.LotId },
                    principalTable: "StockLots",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_InvoiceLines_BranchId_ProductId",
            table: "InvoiceLines",
            columns: new[] { "BranchId", "ProductId" });

        migrationBuilder.CreateIndex(
            name: "IX_StockImportBatches_BranchId_IsActive",
            table: "StockImportBatches",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_StockImportBatches_BranchId_RequestId",
            table: "StockImportBatches",
            columns: new[] { "BranchId", "RequestId" },
            unique: true,
            filter: "[RequestId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_StockLots_BranchId_IsActive",
            table: "StockLots",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_StockLots_BranchId_ProductId_ExpiresOn",
            table: "StockLots",
            columns: new[] { "BranchId", "ProductId", "ExpiresOn" });

        migrationBuilder.CreateIndex(
            name: "IX_StockLots_BranchId_SourceSystem_SourceId",
            table: "StockLots",
            columns: new[] { "BranchId", "SourceSystem", "SourceId" },
            unique: true,
            filter: "[SourceSystem] IS NOT NULL AND [SourceId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_BranchId_InvoiceId",
            table: "StockMovements",
            columns: new[] { "BranchId", "InvoiceId" });

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_BranchId_IsActive",
            table: "StockMovements",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_BranchId_LotId_CreatedAtUtc",
            table: "StockMovements",
            columns: new[] { "BranchId", "LotId", "CreatedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_StockProducts_BranchId_IsActive",
            table: "StockProducts",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_StockProducts_BranchId_NormalizedName",
            table: "StockProducts",
            columns: new[] { "BranchId", "NormalizedName" },
            unique: true,
            filter: "[NormalizedName] IS NOT NULL");

        migrationBuilder.AddForeignKey(
            name: "FK_InvoiceLines_StockProducts_BranchId_ProductId",
            table: "InvoiceLines",
            columns: new[] { "BranchId", "ProductId" },
            principalTable: "StockProducts",
            principalColumns: new[] { "BranchId", "Id" },
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_InvoiceLines_StockProducts_BranchId_ProductId",
            table: "InvoiceLines");

        migrationBuilder.DropTable(
            name: "StockImportBatches");

        migrationBuilder.DropTable(
            name: "StockMovements");

        migrationBuilder.DropTable(
            name: "StockLots");

        migrationBuilder.DropTable(
            name: "StockProducts");

        migrationBuilder.DropIndex(
            name: "IX_InvoiceLines_BranchId_ProductId",
            table: "InvoiceLines");

        migrationBuilder.DropColumn(
            name: "ProductId",
            table: "InvoiceLines");

        migrationBuilder.AlterColumn<Guid>(
            name: "ServiceId",
            table: "InvoiceLines",
            type: "uniqueidentifier",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
            oldClrType: typeof(Guid),
            oldType: "uniqueidentifier",
            oldNullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Description",
            table: "InvoiceLines",
            type: "nvarchar(120)",
            maxLength: 120,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(300)",
            oldMaxLength: 300);
    }
}
