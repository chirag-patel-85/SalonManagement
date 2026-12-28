using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.Api.Migrations;

/// <inheritdoc />
public partial class _20261228070636_Phase2Operations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "ScheduleRevision",
            table: "Branches",
            type: "bigint",
            nullable: false,
            defaultValue: 0L);

        migrationBuilder.CreateTable(
            name: "Clients",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                NormalizedPhone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                Address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                Gender = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Source = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                DateOfBirth = table.Column<DateOnly>(type: "date", nullable: true),
                Anniversary = table.Column<DateOnly>(type: "date", nullable: true),
                Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Clients", x => x.Id);
                table.UniqueConstraint("AK_Clients_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_Clients_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Employees",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                Department = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Speciality = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                StartMinute = table.Column<int>(type: "int", nullable: false),
                EndMinute = table.Column<int>(type: "int", nullable: false),
                WorkingDays = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                JoinedOn = table.Column<DateOnly>(type: "date", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Employees", x => x.Id);
                table.UniqueConstraint("AK_Employees_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_Employees_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ServiceCategories",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                NormalizedName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ServiceCategories", x => x.Id);
                table.UniqueConstraint("AK_ServiceCategories_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_ServiceCategories_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Appointments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                ClientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Source = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                StartsAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                EndsAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                Total = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Appointments", x => x.Id);
                table.UniqueConstraint("AK_Appointments_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_Appointments_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Appointments_Clients_BranchId_ClientId",
                    columns: x => new { x.BranchId, x.ClientId },
                    principalTable: "Clients",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Enquiries",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                Subject = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                Temperature = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Source = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                Response = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                FollowUpOn = table.Column<DateOnly>(type: "date", nullable: false),
                AssignedEmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                ClientId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Enquiries", x => x.Id);
                table.UniqueConstraint("AK_Enquiries_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_Enquiries_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Enquiries_Clients_BranchId_ClientId",
                    columns: x => new { x.BranchId, x.ClientId },
                    principalTable: "Clients",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Enquiries_Employees_BranchId_AssignedEmployeeId",
                    columns: x => new { x.BranchId, x.AssignedEmployeeId },
                    principalTable: "Employees",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Services",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DurationMinutes = table.Column<int>(type: "int", nullable: false),
                Price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                MembershipPrice = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                RewardPoints = table.Column<int>(type: "int", nullable: false),
                Audience = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                HideOnWebsite = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Services", x => x.Id);
                table.UniqueConstraint("AK_Services_BranchId_Id", x => new { x.BranchId, x.Id });
                table.ForeignKey(
                    name: "FK_Services_Branches_BranchId",
                    column: x => x.BranchId,
                    principalTable: "Branches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Services_ServiceCategories_BranchId_CategoryId",
                    columns: x => new { x.BranchId, x.CategoryId },
                    principalTable: "ServiceCategories",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "AppointmentItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BranchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AppointmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProviderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ServiceName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                ProviderName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                DurationMinutes = table.Column<int>(type: "int", nullable: false),
                Price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                StartsAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                EndsAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AppointmentItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_AppointmentItems_Appointments_BranchId_AppointmentId",
                    columns: x => new { x.BranchId, x.AppointmentId },
                    principalTable: "Appointments",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AppointmentItems_Employees_BranchId_ProviderId",
                    columns: x => new { x.BranchId, x.ProviderId },
                    principalTable: "Employees",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_AppointmentItems_Services_BranchId_ServiceId",
                    columns: x => new { x.BranchId, x.ServiceId },
                    principalTable: "Services",
                    principalColumns: new[] { "BranchId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AppointmentItems_BranchId_AppointmentId",
            table: "AppointmentItems",
            columns: new[] { "BranchId", "AppointmentId" });

        migrationBuilder.CreateIndex(
            name: "IX_AppointmentItems_BranchId_ProviderId_StartsAtUtc_EndsAtUtc",
            table: "AppointmentItems",
            columns: new[] { "BranchId", "ProviderId", "StartsAtUtc", "EndsAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_AppointmentItems_BranchId_ServiceId",
            table: "AppointmentItems",
            columns: new[] { "BranchId", "ServiceId" });

        migrationBuilder.CreateIndex(
            name: "IX_Appointments_BranchId_ClientId",
            table: "Appointments",
            columns: new[] { "BranchId", "ClientId" });

        migrationBuilder.CreateIndex(
            name: "IX_Appointments_BranchId_IsActive",
            table: "Appointments",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_Appointments_BranchId_RequestId",
            table: "Appointments",
            columns: new[] { "BranchId", "RequestId" },
            unique: true,
            filter: "[RequestId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Appointments_BranchId_StartsAtUtc_Status",
            table: "Appointments",
            columns: new[] { "BranchId", "StartsAtUtc", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_Clients_BranchId_IsActive",
            table: "Clients",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_Clients_BranchId_Name",
            table: "Clients",
            columns: new[] { "BranchId", "Name" });

        migrationBuilder.CreateIndex(
            name: "IX_Clients_BranchId_NormalizedPhone",
            table: "Clients",
            columns: new[] { "BranchId", "NormalizedPhone" },
            unique: true,
            filter: "[NormalizedPhone] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Employees_BranchId_Code",
            table: "Employees",
            columns: new[] { "BranchId", "Code" },
            unique: true,
            filter: "[Code] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Employees_BranchId_IsActive",
            table: "Employees",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_Enquiries_BranchId_AssignedEmployeeId",
            table: "Enquiries",
            columns: new[] { "BranchId", "AssignedEmployeeId" });

        migrationBuilder.CreateIndex(
            name: "IX_Enquiries_BranchId_ClientId",
            table: "Enquiries",
            columns: new[] { "BranchId", "ClientId" });

        migrationBuilder.CreateIndex(
            name: "IX_Enquiries_BranchId_FollowUpOn_Status",
            table: "Enquiries",
            columns: new[] { "BranchId", "FollowUpOn", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_Enquiries_BranchId_IsActive",
            table: "Enquiries",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_ServiceCategories_BranchId_IsActive",
            table: "ServiceCategories",
            columns: new[] { "BranchId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_ServiceCategories_BranchId_NormalizedName",
            table: "ServiceCategories",
            columns: new[] { "BranchId", "NormalizedName" },
            unique: true,
            filter: "[NormalizedName] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Services_BranchId_CategoryId",
            table: "Services",
            columns: new[] { "BranchId", "CategoryId" });

        migrationBuilder.CreateIndex(
            name: "IX_Services_BranchId_Code",
            table: "Services",
            columns: new[] { "BranchId", "Code" },
            unique: true,
            filter: "[Code] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Services_BranchId_IsActive",
            table: "Services",
            columns: new[] { "BranchId", "IsActive" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AppointmentItems");

        migrationBuilder.DropTable(
            name: "Enquiries");

        migrationBuilder.DropTable(
            name: "Appointments");

        migrationBuilder.DropTable(
            name: "Services");

        migrationBuilder.DropTable(
            name: "Employees");

        migrationBuilder.DropTable(
            name: "Clients");

        migrationBuilder.DropTable(
            name: "ServiceCategories");

        migrationBuilder.DropColumn(
            name: "ScheduleRevision",
            table: "Branches");
    }
}
