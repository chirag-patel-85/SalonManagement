using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.SqliteMigrations.Migrations;

/// <inheritdoc />
public partial class _20261231104216_StockInventory : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<Guid>(
            name: "ServiceId",
            table: "InvoiceLines",
            type: "TEXT",
            nullable: true,
            oldClrType: typeof(Guid),
            oldType: "TEXT");

        migrationBuilder.AddColumn<Guid>(
            name: "ProductId",
            table: "InvoiceLines",
            type: "TEXT",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "StockImportBatches",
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
                ImportedCount = table.Column<int>(type: "INTEGER", nullable: false)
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
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                NormalizedName = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                PackSize = table.Column<decimal>(type: "TEXT", precision: 19, scale: 6, nullable: false),
                Unit = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                SalePriceMinor = table.Column<long>(type: "INTEGER", nullable: false)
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
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                ProductId = table.Column<Guid>(type: "TEXT", nullable: false),
                LotNumber = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                ExpiresOn = table.Column<DateOnly>(type: "TEXT", nullable: true),
                OpeningMilliunits = table.Column<long>(type: "INTEGER", nullable: false),
                RemainingMilliunits = table.Column<long>(type: "INTEGER", nullable: false),
                PurchasePriceMinor = table.Column<long>(type: "INTEGER", nullable: true),
                SourceSystem = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                SourceId = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                ImportFingerprint = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                SourceMetadataJson = table.Column<string>(type: "TEXT", nullable: false)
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
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                LotId = table.Column<Guid>(type: "TEXT", nullable: false),
                DeltaMilliunits = table.Column<long>(type: "INTEGER", nullable: false),
                Kind = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                Reference = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                Party = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                InvoiceId = table.Column<Guid>(type: "TEXT", nullable: true)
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
            unique: true);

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
            unique: true);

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
            type: "TEXT",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
            oldClrType: typeof(Guid),
            oldType: "TEXT",
            oldNullable: true);
    }
}
