using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.Api.Migrations;

/// <inheritdoc />
public partial class _20261231063757_ClientDirectory : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "AssignedEmployeeId",
            table: "Clients",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ClientCode",
            table: "Clients",
            type: "nvarchar(50)",
            maxLength: 50,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<Guid>(
            name: "ImportBatchId",
            table: "Clients",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<DateOnly>(
            name: "ImportedFirstVisit",
            table: "Clients",
            type: "date",
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "ImportedLastBillAmount",
            table: "Clients",
            type: "decimal(19,4)",
            precision: 19,
            scale: 4,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ImportedLastProviders",
            table: "Clients",
            type: "nvarchar(2000)",
            maxLength: 2000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "ImportedLastServices",
            table: "Clients",
            type: "nvarchar(4000)",
            maxLength: 4000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<DateOnly>(
            name: "ImportedLastVisit",
            table: "Clients",
            type: "date",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ImportedPoints",
            table: "Clients",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "InviteCode",
            table: "Clients",
            type: "nvarchar(80)",
            maxLength: 80,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "SourceMetadataJson",
            table: "Clients",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "SourceRecordId",
            table: "Clients",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SourceSystem",
            table: "Clients",
            type: "nvarchar(80)",
            maxLength: 80,
            nullable: false,
            defaultValue: "salon-workspace");

        migrationBuilder.CreateTable(
            name: "ClientImportBatches",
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
                ImportedCount = table.Column<int>(type: "int", nullable: false)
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
