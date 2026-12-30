using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.SqliteMigrations.Migrations;

/// <inheritdoc />
public partial class _20261230041459_Phase3Billing : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "InvoiceSequence",
            table: "Branches",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0L);

        migrationBuilder.AddColumn<long>(
            name: "ReceiptSequence",
            table: "Branches",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0L);

        migrationBuilder.CreateTable(
            name: "Invoices",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                RequestId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatePayload = table.Column<string>(type: "TEXT", maxLength: 20000, nullable: false),
                ClientId = table.Column<Guid>(type: "TEXT", nullable: false),
                AppointmentId = table.Column<Guid>(type: "TEXT", nullable: true),
                AppointmentVersion = table.Column<Guid>(type: "TEXT", nullable: true),
                Number = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                ClientName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                ClientPhone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                ClientAddress = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                BranchName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                BranchAddress = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                CurrencyCode = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                TimeZoneId = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                DiscountKind = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                DiscountValue = table.Column<decimal>(type: "TEXT", precision: 19, scale: 2, nullable: false),
                TaxPercent = table.Column<decimal>(type: "TEXT", precision: 5, scale: 2, nullable: false),
                SubtotalMinor = table.Column<long>(type: "INTEGER", nullable: false),
                DiscountMinor = table.Column<long>(type: "INTEGER", nullable: false),
                TaxMinor = table.Column<long>(type: "INTEGER", nullable: false),
                TotalMinor = table.Column<long>(type: "INTEGER", nullable: false),
                DueOn = table.Column<DateOnly>(type: "TEXT", nullable: true),
                IssuedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                VoidedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                VoidReason = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Invoices", x => x.Id);
                table.UniqueConstraint("AK_Invoices_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_Invoices_Appointments_BranchId_AppointmentId",
                    columns: x => new { x.BranchId, x.AppointmentId },
                    principalTable: "Appointments",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Invoices_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Invoices_Clients_BranchId_ClientId",
                    columns: x => new { x.BranchId, x.ClientId },
                    principalTable: "Clients",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PaymentReceipts",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                RequestId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatePayload = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                Number = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                ClientId = table.Column<Guid>(type: "TEXT", nullable: false),
                ClientName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                ClientPhone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                BranchName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                CurrencyCode = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                TimeZoneId = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                AmountMinor = table.Column<long>(type: "INTEGER", nullable: false),
                Method = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Reference = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                ReversedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                ReversalReason = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PaymentReceipts", x => x.Id);
                table.UniqueConstraint("AK_PaymentReceipts_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_PaymentReceipts_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PaymentReceipts_Clients_BranchId_ClientId",
                    columns: x => new { x.BranchId, x.ClientId },
                    principalTable: "Clients",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "InvoiceLines",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                InvoiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                Position = table.Column<int>(type: "INTEGER", nullable: false),
                ServiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                ProviderName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                UnitPriceMinor = table.Column<long>(type: "INTEGER", nullable: false),
                TotalMinor = table.Column<long>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InvoiceLines", x => x.Id);
                table.ForeignKey(
                    name: "FK_InvoiceLines_Invoices_BranchId_InvoiceId",
                    columns: x => new { x.BranchId, x.InvoiceId },
                    principalTable: "Invoices",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_InvoiceLines_Services_BranchId_ServiceId",
                    columns: x => new { x.BranchId, x.ServiceId },
                    principalTable: "Services",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PaymentAllocations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                RequestId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatePayload = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                PaymentReceiptId = table.Column<Guid>(type: "TEXT", nullable: false),
                InvoiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                AmountMinor = table.Column<long>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                ReversedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                ReversalReason = table.Column<string>(type: "TEXT", maxLength: 600, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PaymentAllocations", x => x.Id);
                table.ForeignKey(
                    name: "FK_PaymentAllocations_Invoices_BranchId_InvoiceId",
                    columns: x => new { x.BranchId, x.InvoiceId },
                    principalTable: "Invoices",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_PaymentAllocations_PaymentReceipts_BranchId_PaymentReceiptId",
                    columns: x => new { x.BranchId, x.PaymentReceiptId },
                    principalTable: "PaymentReceipts",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_InvoiceLines_BranchId_InvoiceId",
            table: "InvoiceLines",
            columns: new[] { "BranchId", "InvoiceId" });

        migrationBuilder.CreateIndex(
            name: "IX_InvoiceLines_BranchId_ServiceId",
            table: "InvoiceLines",
            columns: new[] { "BranchId", "ServiceId" });

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_BranchId_AppointmentId",
            table: "Invoices",
            columns: new[] { "BranchId", "AppointmentId" });

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_BranchId_ClientId_Status",
            table: "Invoices",
            columns: new[] { "BranchId", "ClientId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_BranchId_IsActive",
            table: "Invoices",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_BranchId_Number",
            table: "Invoices",
            columns: new[] { "BranchId", "Number" },
            unique: true,
            filter: "[Number] <> ''");

        migrationBuilder.CreateIndex(
            name: "IX_Invoices_BranchId_RequestId",
            table: "Invoices",
            columns: new[] { "BranchId", "RequestId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PaymentAllocations_BranchId_InvoiceId",
            table: "PaymentAllocations",
            columns: new[] { "BranchId", "InvoiceId" });

        migrationBuilder.CreateIndex(
            name: "IX_PaymentAllocations_BranchId_PaymentReceiptId",
            table: "PaymentAllocations",
            columns: new[] { "BranchId", "PaymentReceiptId" });

        migrationBuilder.CreateIndex(
            name: "IX_PaymentAllocations_BranchId_RequestId",
            table: "PaymentAllocations",
            columns: new[] { "BranchId", "RequestId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PaymentReceipts_BranchId_ClientId",
            table: "PaymentReceipts",
            columns: new[] { "BranchId", "ClientId" });

        migrationBuilder.CreateIndex(
            name: "IX_PaymentReceipts_BranchId_IsActive",
            table: "PaymentReceipts",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_PaymentReceipts_BranchId_Number",
            table: "PaymentReceipts",
            columns: new[] { "BranchId", "Number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PaymentReceipts_BranchId_RequestId",
            table: "PaymentReceipts",
            columns: new[] { "BranchId", "RequestId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "InvoiceLines");

        migrationBuilder.DropTable(
            name: "PaymentAllocations");

        migrationBuilder.DropTable(
            name: "Invoices");

        migrationBuilder.DropTable(
            name: "PaymentReceipts");

        migrationBuilder.DropColumn(
            name: "InvoiceSequence",
            table: "Branches");

        migrationBuilder.DropColumn(
            name: "ReceiptSequence",
            table: "Branches");
    }
}
