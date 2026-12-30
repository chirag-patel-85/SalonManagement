using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.SqliteMigrations.Migrations;

/// <inheritdoc />
public partial class _20261230052321_ExpensesAndImport : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ExpenseImportBatches",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                FileName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                FileFingerprint = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                SourceSystem = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                PreviewedByUserId = table.Column<string>(type: "TEXT", maxLength: 450, nullable: false),
                RowsJson = table.Column<string>(type: "TEXT", nullable: false),
                WarningsJson = table.Column<string>(type: "TEXT", nullable: false),
                CommittedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                CommitRequestId = table.Column<Guid>(type: "TEXT", nullable: true),
                SelectedRowsJson = table.Column<string>(type: "TEXT", nullable: false),
                ImportedCount = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExpenseImportBatches", x => x.Id);
                table.UniqueConstraint("AK_ExpenseImportBatches_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_ExpenseImportBatches_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Expenses",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                RequestId = table.Column<Guid>(type: "TEXT", nullable: false),
                CreatePayload = table.Column<string>(type: "TEXT", nullable: false),
                SpentOn = table.Column<DateOnly>(type: "TEXT", nullable: false),
                Type = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                AmountMinor = table.Column<long>(type: "INTEGER", nullable: false),
                PaymentMode = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                Recipient = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                PaidBy = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                CurrencyCode = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                RecordedByUserId = table.Column<string>(type: "TEXT", maxLength: 450, nullable: false),
                SourceSystem = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                SourceRecordId = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                SourceFileName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                SourceMetadataJson = table.Column<string>(type: "TEXT", nullable: false),
                SourceRow = table.Column<int>(type: "INTEGER", nullable: true),
                SourceCreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                MatchFingerprint = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                ContentFingerprint = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                ImportBatchId = table.Column<Guid>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Expenses", x => x.Id);
                table.UniqueConstraint("AK_Expenses_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_Expenses_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Expenses_ExpenseImportBatches_BranchId_ImportBatchId",
                    columns: x => new { x.BranchId, x.ImportBatchId },
                    principalTable: "ExpenseImportBatches",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ExpenseImportBatches_BranchId_CommitRequestId",
            table: "ExpenseImportBatches",
            columns: new[] { "BranchId", "CommitRequestId" },
            unique: true,
            filter: "[CommitRequestId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ExpenseImportBatches_BranchId_IsActive",
            table: "ExpenseImportBatches",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_Expenses_BranchId_ImportBatchId",
            table: "Expenses",
            columns: new[] { "BranchId", "ImportBatchId" });

        migrationBuilder.CreateIndex(
            name: "IX_Expenses_BranchId_IsActive",
            table: "Expenses",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_Expenses_BranchId_MatchFingerprint",
            table: "Expenses",
            columns: new[] { "BranchId", "MatchFingerprint" });

        migrationBuilder.CreateIndex(
            name: "IX_Expenses_BranchId_RequestId",
            table: "Expenses",
            columns: new[] { "BranchId", "RequestId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Expenses_BranchId_SourceSystem_SourceRecordId",
            table: "Expenses",
            columns: new[] { "BranchId", "SourceSystem", "SourceRecordId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Expenses_BranchId_SpentOn",
            table: "Expenses",
            columns: new[] { "BranchId", "SpentOn" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Expenses");

        migrationBuilder.DropTable(
            name: "ExpenseImportBatches");
    }
}
