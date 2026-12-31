using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.SqliteMigrations.Migrations;

/// <inheritdoc />
public partial class _20261231063805_ClientDirectory : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "AssignedEmployeeId",
            table: "Clients",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ClientCode",
            table: "Clients",
            type: "TEXT",
            maxLength: 50,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<Guid>(
            name: "ImportBatchId",
            table: "Clients",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<DateOnly>(
            name: "ImportedFirstVisit",
            table: "Clients",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "ImportedLastBillAmount",
            table: "Clients",
            type: "TEXT",
            precision: 19,
            scale: 4,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ImportedLastProviders",
            table: "Clients",
            type: "TEXT",
            maxLength: 2000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "ImportedLastServices",
            table: "Clients",
            type: "TEXT",
            maxLength: 4000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<DateOnly>(
            name: "ImportedLastVisit",
            table: "Clients",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ImportedPoints",
            table: "Clients",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "InviteCode",
            table: "Clients",
            type: "TEXT",
            maxLength: 80,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "SourceMetadataJson",
            table: "Clients",
            type: "TEXT",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "SourceRecordId",
            table: "Clients",
            type: "TEXT",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SourceSystem",
            table: "Clients",
            type: "TEXT",
            maxLength: 80,
            nullable: false,
            defaultValue: "salon-workspace");

        migrationBuilder.CreateTable(
            name: "ClientImportBatches",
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
                CommitRequestId = table.Column<Guid>(type: "TEXT", nullable: true),
                SelectionJson = table.Column<string>(type: "TEXT", nullable: false),
                ImportedCount = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ClientImportBatches", x => x.Id);
                table.UniqueConstraint("AK_ClientImportBatches_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_ClientImportBatches_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Clients_BranchId_AssignedEmployeeId",
            table: "Clients",
            columns: new[] { "BranchId", "AssignedEmployeeId" });

        migrationBuilder.CreateIndex(
            name: "IX_Clients_BranchId_ClientCode",
            table: "Clients",
            columns: new[] { "BranchId", "ClientCode" },
            unique: true,
            filter: "[ClientCode] <> ''");

        migrationBuilder.CreateIndex(
            name: "IX_Clients_BranchId_ImportBatchId",
            table: "Clients",
            columns: new[] { "BranchId", "ImportBatchId" });

        migrationBuilder.CreateIndex(
            name: "IX_Clients_BranchId_InviteCode",
            table: "Clients",
            columns: new[] { "BranchId", "InviteCode" },
            unique: true,
            filter: "[InviteCode] <> ''");

        migrationBuilder.CreateIndex(
            name: "IX_Clients_BranchId_SourceSystem_SourceRecordId",
            table: "Clients",
            columns: new[] { "BranchId", "SourceSystem", "SourceRecordId" },
            unique: true,
            filter: "[SourceRecordId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ClientImportBatches_BranchId_CommitRequestId",
            table: "ClientImportBatches",
            columns: new[] { "BranchId", "CommitRequestId" },
            unique: true,
            filter: "[CommitRequestId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_ClientImportBatches_BranchId_IsActive",
            table: "ClientImportBatches",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.AddForeignKey(
            name: "FK_Clients_ClientImportBatches_BranchId_ImportBatchId",
            table: "Clients",
            columns: new[] { "BranchId", "ImportBatchId" },
            principalTable: "ClientImportBatches",
            principalColumns: new[] { "BranchId", "Id" },
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Clients_Employees_BranchId_AssignedEmployeeId",
            table: "Clients",
            columns: new[] { "BranchId", "AssignedEmployeeId" },
            principalTable: "Employees",
            principalColumns: new[] { "BranchId", "Id" },
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Clients_ClientImportBatches_BranchId_ImportBatchId",
            table: "Clients");

        migrationBuilder.DropForeignKey(
            name: "FK_Clients_Employees_BranchId_AssignedEmployeeId",
            table: "Clients");

        migrationBuilder.DropTable(
            name: "ClientImportBatches");

        migrationBuilder.DropIndex(
            name: "IX_Clients_BranchId_AssignedEmployeeId",
            table: "Clients");

        migrationBuilder.DropIndex(
            name: "IX_Clients_BranchId_ClientCode",
            table: "Clients");

        migrationBuilder.DropIndex(
            name: "IX_Clients_BranchId_ImportBatchId",
            table: "Clients");

        migrationBuilder.DropIndex(
            name: "IX_Clients_BranchId_InviteCode",
            table: "Clients");

        migrationBuilder.DropIndex(
            name: "IX_Clients_BranchId_SourceSystem_SourceRecordId",
            table: "Clients");

        migrationBuilder.DropColumn(
            name: "AssignedEmployeeId",
            table: "Clients");

        migrationBuilder.DropColumn(
            name: "ClientCode",
            table: "Clients");

        migrationBuilder.DropColumn(
            name: "ImportBatchId",
            table: "Clients");

        migrationBuilder.DropColumn(
            name: "ImportedFirstVisit",
            table: "Clients");

        migrationBuilder.DropColumn(
            name: "ImportedLastBillAmount",
            table: "Clients");

        migrationBuilder.DropColumn(
            name: "ImportedLastProviders",
            table: "Clients");

        migrationBuilder.DropColumn(
            name: "ImportedLastServices",
            table: "Clients");

        migrationBuilder.DropColumn(
            name: "ImportedLastVisit",
            table: "Clients");

        migrationBuilder.DropColumn(
            name: "ImportedPoints",
            table: "Clients");

        migrationBuilder.DropColumn(
            name: "InviteCode",
            table: "Clients");

        migrationBuilder.DropColumn(
            name: "SourceMetadataJson",
            table: "Clients");

        migrationBuilder.DropColumn(
            name: "SourceRecordId",
            table: "Clients");

        migrationBuilder.DropColumn(
            name: "SourceSystem",
            table: "Clients");
    }
}
