using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.Api.Migrations;

/// <inheritdoc />
public partial class _20261231115836_VendorPurchases : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "PurchaseId",
            table: "StockMovements",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "PurchaseLineId",
            table: "StockLots",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<long>(
            name: "SalePriceMinor",
            table: "StockLots",
            type: "bigint",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ProductVendors",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                NormalizedPhone = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                GstNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductVendors", x => x.Id);
                table.UniqueConstraint("AK_ProductVendors_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_ProductVendors_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "StockPurchases",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatePayload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                VendorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                VendorName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                VendorPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                VendorGstNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                InvoiceNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                NormalizedInvoiceNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                PurchasedOn = table.Column<DateOnly>(type: "date", nullable: false),
                CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                DiscountKind = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                DiscountValue = table.Column<decimal>(type: "decimal(19,2)", precision: 19, scale: 2, nullable: false),
                TaxPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                SubtotalMinor = table.Column<long>(type: "bigint", nullable: false),
                DiscountMinor = table.Column<long>(type: "bigint", nullable: false),
                TaxMinor = table.Column<long>(type: "bigint", nullable: false),
                ShippingMinor = table.Column<long>(type: "bigint", nullable: false),
                TotalMinor = table.Column<long>(type: "bigint", nullable: false),
                PaidMinor = table.Column<long>(type: "bigint", nullable: false),
                PaymentMethod = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                PaymentReference = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                UpdatedProductPrices = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockPurchases", x => x.Id);
                table.UniqueConstraint("AK_StockPurchases_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_StockPurchases_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StockPurchases_ProductVendors_BranchId_VendorId",
                    columns: x => new { x.BranchId, x.VendorId },
                    principalTable: "ProductVendors",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "StockPurchaseLines",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                PurchaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Position = table.Column<int>(type: "int", nullable: false),
                ProductName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                Volume = table.Column<decimal>(type: "decimal(28,12)", precision: 28, scale: 12, nullable: false),
                Unit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Quantity = table.Column<decimal>(type: "decimal(28,12)", precision: 28, scale: 12, nullable: false),
                MrpMinor = table.Column<long>(type: "bigint", nullable: true),
                UnitPriceMinor = table.Column<long>(type: "bigint", nullable: false),
                SalePriceMinor = table.Column<long>(type: "bigint", nullable: false),
                TotalMinor = table.Column<long>(type: "bigint", nullable: false),
                ExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                LotNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockPurchaseLines", x => x.Id);
                table.UniqueConstraint("AK_StockPurchaseLines_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_StockPurchaseLines_StockProducts_BranchId_ProductId",
                    columns: x => new { x.BranchId, x.ProductId },
                    principalTable: "StockProducts",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_StockPurchaseLines_StockPurchases_BranchId_PurchaseId",
                    columns: x => new { x.BranchId, x.PurchaseId },
                    principalTable: "StockPurchases",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_BranchId_PurchaseId",
            table: "StockMovements",
            columns: new[] { "BranchId", "PurchaseId" });

        migrationBuilder.CreateIndex(
            name: "IX_StockLots_BranchId_PurchaseLineId",
            table: "StockLots",
            columns: new[] { "BranchId", "PurchaseLineId" });

        migrationBuilder.CreateIndex(
            name: "IX_ProductVendors_BranchId_IsActive",
            table: "ProductVendors",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_ProductVendors_BranchId_NormalizedPhone",
            table: "ProductVendors",
            columns: new[] { "BranchId", "NormalizedPhone" },
            unique: true,
            filter: "[NormalizedPhone] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_StockPurchaseLines_BranchId_ProductId",
            table: "StockPurchaseLines",
            columns: new[] { "BranchId", "ProductId" });

        migrationBuilder.CreateIndex(
            name: "IX_StockPurchaseLines_BranchId_PurchaseId_Position",
            table: "StockPurchaseLines",
            columns: new[] { "BranchId", "PurchaseId", "Position" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_StockPurchases_BranchId_IsActive",
            table: "StockPurchases",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_StockPurchases_BranchId_RequestId",
            table: "StockPurchases",
            columns: new[] { "BranchId", "RequestId" },
            unique: true,
            filter: "[RequestId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_StockPurchases_BranchId_VendorId_NormalizedInvoiceNumber",
            table: "StockPurchases",
            columns: new[] { "BranchId", "VendorId", "NormalizedInvoiceNumber" },
            unique: true,
            filter: "[VendorId] IS NOT NULL AND [NormalizedInvoiceNumber] IS NOT NULL");

        migrationBuilder.AddForeignKey(
            name: "FK_StockLots_StockPurchaseLines_BranchId_PurchaseLineId",
            table: "StockLots",
            columns: new[] { "BranchId", "PurchaseLineId" },
            principalTable: "StockPurchaseLines",
            principalColumns: new[] { "BranchId", "Id" },
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_StockMovements_StockPurchases_BranchId_PurchaseId",
            table: "StockMovements",
            columns: new[] { "BranchId", "PurchaseId" },
            principalTable: "StockPurchases",
            principalColumns: new[] { "BranchId", "Id" },
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_StockLots_StockPurchaseLines_BranchId_PurchaseLineId",
            table: "StockLots");

        migrationBuilder.DropForeignKey(
            name: "FK_StockMovements_StockPurchases_BranchId_PurchaseId",
            table: "StockMovements");

        migrationBuilder.DropTable(
            name: "StockPurchaseLines");

        migrationBuilder.DropTable(
            name: "StockPurchases");

        migrationBuilder.DropTable(
            name: "ProductVendors");

        migrationBuilder.DropIndex(
            name: "IX_StockMovements_BranchId_PurchaseId",
            table: "StockMovements");

        migrationBuilder.DropIndex(
            name: "IX_StockLots_BranchId_PurchaseLineId",
            table: "StockLots");

        migrationBuilder.DropColumn(
            name: "PurchaseId",
            table: "StockMovements");

        migrationBuilder.DropColumn(
            name: "PurchaseLineId",
            table: "StockLots");

        migrationBuilder.DropColumn(
            name: "SalePriceMinor",
            table: "StockLots");
    }
}
