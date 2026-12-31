using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.SqliteMigrations.Migrations;

/// <inheritdoc />
public partial class _20261231053208_ManagementModules : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AccountUserId",
            table: "Employees",
            type: "TEXT",
            maxLength: 450,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Address",
            table: "Employees",
            type: "TEXT",
            maxLength: 500,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "AttendanceId",
            table: "Employees",
            type: "TEXT",
            maxLength: 40,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<DateOnly>(
            name: "DateOfBirth",
            table: "Employees",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "EmergencyPerson",
            table: "Employees",
            type: "TEXT",
            maxLength: 120,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "EmergencyPhone",
            table: "Employees",
            type: "TEXT",
            maxLength: 30,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "Gender",
            table: "Employees",
            type: "TEXT",
            maxLength: 20,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<decimal>(
            name: "MonthlySalary",
            table: "Employees",
            type: "TEXT",
            precision: 19,
            scale: 4,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<decimal>(
            name: "ProductCommission",
            table: "Employees",
            type: "TEXT",
            precision: 19,
            scale: 4,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<string>(
            name: "ProviderType",
            table: "Employees",
            type: "TEXT",
            maxLength: 100,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<decimal>(
            name: "ServiceCommission",
            table: "Employees",
            type: "TEXT",
            precision: 19,
            scale: 4,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.AddColumn<string>(
            name: "Email",
            table: "Branches",
            type: "TEXT",
            maxLength: 256,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<int>(
            name: "EndMinute",
            table: "Branches",
            type: "INTEGER",
            nullable: false,
            defaultValue: 1200);

        migrationBuilder.AddColumn<string>(
            name: "GstNumber",
            table: "Branches",
            type: "TEXT",
            maxLength: 30,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<byte[]>(
            name: "Logo",
            table: "Branches",
            type: "BLOB",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "LogoContentType",
            table: "Branches",
            type: "TEXT",
            maxLength: 80,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "Phone",
            table: "Branches",
            type: "TEXT",
            maxLength: 30,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<Guid>(
            name: "ProfileVersion",
            table: "Branches",
            type: "TEXT",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.AddColumn<string>(
            name: "SalonName",
            table: "Branches",
            type: "TEXT",
            maxLength: 120,
            nullable: false,
            defaultValue: "Salon Workspace");

        migrationBuilder.AddColumn<int>(
            name: "StartMinute",
            table: "Branches",
            type: "INTEGER",
            nullable: false,
            defaultValue: 480);

        migrationBuilder.AddColumn<string>(
            name: "Website",
            table: "Branches",
            type: "TEXT",
            maxLength: 300,
            nullable: false,
            defaultValue: "");

        migrationBuilder.CreateTable(
            name: "BranchHolidays",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BranchHolidays", x => x.Id);
                table.UniqueConstraint("AK_BranchHolidays_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_BranchHolidays_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "BranchSettings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                RemindersEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                Birthday = table.Column<bool>(type: "INTEGER", nullable: false),
                Anniversary = table.Column<bool>(type: "INTEGER", nullable: false),
                Appointments = table.Column<bool>(type: "INTEGER", nullable: false),
                PendingPayments = table.Column<bool>(type: "INTEGER", nullable: false),
                PackageExpiry = table.Column<bool>(type: "INTEGER", nullable: false),
                RedeemPoints = table.Column<int>(type: "INTEGER", nullable: false),
                RedeemPrice = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false),
                MaximumRedeemPoints = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BranchSettings", x => x.Id);
                table.UniqueConstraint("AK_BranchSettings_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_BranchSettings_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Coupons",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                Code = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                Discount = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false),
                DiscountType = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                MinimumBillAmount = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false),
                MaximumDiscountAmount = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false),
                CouponsPerUser = table.Column<int>(type: "INTEGER", nullable: false),
                ValidUntil = table.Column<DateOnly>(type: "TEXT", nullable: false),
                RewardPoints = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Coupons", x => x.Id);
                table.UniqueConstraint("AK_Coupons_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_Coupons_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Memberships",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                NormalizedName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                Price = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false),
                DurationDays = table.Column<int>(type: "INTEGER", nullable: false),
                RewardPointsOnPurchase = table.Column<int>(type: "INTEGER", nullable: false),
                ServiceDiscount = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false),
                ServiceDiscountType = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                ProductDiscount = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false),
                ProductDiscountType = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                PackageDiscount = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false),
                PackageDiscountType = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                RewardPointsBoost = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false),
                MinimumRewardPoints = table.Column<int>(type: "INTEGER", nullable: false),
                Condition = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                MinimumBilledAmount = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Memberships", x => x.Id);
                table.UniqueConstraint("AK_Memberships_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_Memberships_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ProviderCommissions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                EmployeeId = table.Column<Guid>(type: "TEXT", nullable: false),
                ServiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                Percent = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProviderCommissions", x => x.Id);
                table.UniqueConstraint("AK_ProviderCommissions_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_ProviderCommissions_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ProviderCommissions_Employees_BranchId_EmployeeId",
                    columns: x => new { x.BranchId, x.EmployeeId },
                    principalTable: "Employees",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ProviderCommissions_Services_BranchId_ServiceId",
                    columns: x => new { x.BranchId, x.ServiceId },
                    principalTable: "Services",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ProviderDocuments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                EmployeeId = table.Column<Guid>(type: "TEXT", nullable: false),
                Kind = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                FileName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                ContentType = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                Content = table.Column<byte[]>(type: "BLOB", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProviderDocuments", x => x.Id);
                table.UniqueConstraint("AK_ProviderDocuments_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_ProviderDocuments_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ProviderDocuments_Employees_BranchId_EmployeeId",
                    columns: x => new { x.BranchId, x.EmployeeId },
                    principalTable: "Employees",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "SalaryEntries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                EmployeeId = table.Column<Guid>(type: "TEXT", nullable: false),
                EmployeeName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                EmployeeKind = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                PaidOn = table.Column<DateOnly>(type: "TEXT", nullable: false),
                SalaryType = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Amount = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false),
                Comments = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                RequestId = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SalaryEntries", x => x.Id);
                table.UniqueConstraint("AK_SalaryEntries_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_SalaryEntries_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_SalaryEntries_Employees_BranchId_EmployeeId",
                    columns: x => new { x.BranchId, x.EmployeeId },
                    principalTable: "Employees",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ServiceReminders",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                ServiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                IntervalDays = table.Column<int>(type: "INTEGER", nullable: false),
                Message = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ServiceReminders", x => x.Id);
                table.UniqueConstraint("AK_ServiceReminders_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_ServiceReminders_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ServiceReminders_Services_BranchId_ServiceId",
                    columns: x => new { x.BranchId, x.ServiceId },
                    principalTable: "Services",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Employees_AccountUserId",
            table: "Employees",
            column: "AccountUserId",
            unique: true,
            filter: "[AccountUserId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_BranchHolidays_BranchId_Date",
            table: "BranchHolidays",
            columns: new[] { "BranchId", "Date" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_BranchHolidays_BranchId_IsActive",
            table: "BranchHolidays",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_BranchSettings_BranchId",
            table: "BranchSettings",
            column: "BranchId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_BranchSettings_BranchId_IsActive",
            table: "BranchSettings",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_Coupons_BranchId_Code",
            table: "Coupons",
            columns: new[] { "BranchId", "Code" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Coupons_BranchId_IsActive",
            table: "Coupons",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_Memberships_BranchId_IsActive",
            table: "Memberships",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_Memberships_BranchId_NormalizedName",
            table: "Memberships",
            columns: new[] { "BranchId", "NormalizedName" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ProviderCommissions_BranchId_EmployeeId_ServiceId",
            table: "ProviderCommissions",
            columns: new[] { "BranchId", "EmployeeId", "ServiceId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ProviderCommissions_BranchId_IsActive",
            table: "ProviderCommissions",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_ProviderCommissions_BranchId_ServiceId",
            table: "ProviderCommissions",
            columns: new[] { "BranchId", "ServiceId" });

        migrationBuilder.CreateIndex(
            name: "IX_ProviderDocuments_BranchId_EmployeeId_Kind",
            table: "ProviderDocuments",
            columns: new[] { "BranchId", "EmployeeId", "Kind" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ProviderDocuments_BranchId_IsActive",
            table: "ProviderDocuments",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_SalaryEntries_BranchId_EmployeeId",
            table: "SalaryEntries",
            columns: new[] { "BranchId", "EmployeeId" });

        migrationBuilder.CreateIndex(
            name: "IX_SalaryEntries_BranchId_IsActive",
            table: "SalaryEntries",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_SalaryEntries_BranchId_RequestId",
            table: "SalaryEntries",
            columns: new[] { "BranchId", "RequestId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ServiceReminders_BranchId_IsActive",
            table: "ServiceReminders",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_ServiceReminders_BranchId_ServiceId",
            table: "ServiceReminders",
            columns: new[] { "BranchId", "ServiceId" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Employees_AspNetUsers_AccountUserId",
            table: "Employees",
            column: "AccountUserId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Employees_AspNetUsers_AccountUserId",
            table: "Employees");

        migrationBuilder.DropTable(
            name: "BranchHolidays");

        migrationBuilder.DropTable(
            name: "BranchSettings");

        migrationBuilder.DropTable(
            name: "Coupons");

        migrationBuilder.DropTable(
            name: "Memberships");

        migrationBuilder.DropTable(
            name: "ProviderCommissions");

        migrationBuilder.DropTable(
            name: "ProviderDocuments");

        migrationBuilder.DropTable(
            name: "SalaryEntries");

        migrationBuilder.DropTable(
            name: "ServiceReminders");

        migrationBuilder.DropIndex(
            name: "IX_Employees_AccountUserId",
            table: "Employees");

        migrationBuilder.DropColumn(
            name: "AccountUserId",
            table: "Employees");

        migrationBuilder.DropColumn(
            name: "Address",
            table: "Employees");

        migrationBuilder.DropColumn(
            name: "AttendanceId",
            table: "Employees");

        migrationBuilder.DropColumn(
            name: "DateOfBirth",
            table: "Employees");

        migrationBuilder.DropColumn(
            name: "EmergencyPerson",
            table: "Employees");

        migrationBuilder.DropColumn(
            name: "EmergencyPhone",
            table: "Employees");

        migrationBuilder.DropColumn(
            name: "Gender",
            table: "Employees");

        migrationBuilder.DropColumn(
            name: "MonthlySalary",
            table: "Employees");

        migrationBuilder.DropColumn(
            name: "ProductCommission",
            table: "Employees");

        migrationBuilder.DropColumn(
            name: "ProviderType",
            table: "Employees");

        migrationBuilder.DropColumn(
            name: "ServiceCommission",
            table: "Employees");

        migrationBuilder.DropColumn(
            name: "Email",
            table: "Branches");

        migrationBuilder.DropColumn(
            name: "EndMinute",
            table: "Branches");

        migrationBuilder.DropColumn(
            name: "GstNumber",
            table: "Branches");

        migrationBuilder.DropColumn(
            name: "Logo",
            table: "Branches");

        migrationBuilder.DropColumn(
            name: "LogoContentType",
            table: "Branches");

        migrationBuilder.DropColumn(
            name: "Phone",
            table: "Branches");

        migrationBuilder.DropColumn(
            name: "ProfileVersion",
            table: "Branches");

        migrationBuilder.DropColumn(
            name: "SalonName",
            table: "Branches");

        migrationBuilder.DropColumn(
            name: "StartMinute",
            table: "Branches");

        migrationBuilder.DropColumn(
            name: "Website",
            table: "Branches");
    }
}
