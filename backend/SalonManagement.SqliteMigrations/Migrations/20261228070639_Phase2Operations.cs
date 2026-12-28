using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SalonManagement.SqliteMigrations.Migrations;

/// <inheritdoc />
public partial class _20261228070639_Phase2Operations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "ScheduleRevision",
            table: "Branches",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0L);

        migrationBuilder.CreateTable(
            name: "Clients",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                Phone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                NormalizedPhone = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                Address = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                Gender = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Source = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                DateOfBirth = table.Column<DateOnly>(type: "TEXT", nullable: true),
                Anniversary = table.Column<DateOnly>(type: "TEXT", nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false)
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
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                Code = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Kind = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Phone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                Department = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                Speciality = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                StartMinute = table.Column<int>(type: "INTEGER", nullable: false),
                EndMinute = table.Column<int>(type: "INTEGER", nullable: false),
                WorkingDays = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                JoinedOn = table.Column<DateOnly>(type: "TEXT", nullable: true)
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
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                NormalizedName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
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
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                ClientId = table.Column<Guid>(type: "TEXT", nullable: false),
                RequestId = table.Column<Guid>(type: "TEXT", nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Source = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                StartsAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                EndsAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                Total = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false)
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
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                Phone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                Subject = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                Temperature = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Source = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                Response = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                FollowUpOn = table.Column<DateOnly>(type: "TEXT", nullable: false),
                AssignedEmployeeId = table.Column<Guid>(type: "TEXT", nullable: true),
                ClientId = table.Column<Guid>(type: "TEXT", nullable: true)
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
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                Version = table.Column<Guid>(type: "TEXT", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                Code = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                CategoryId = table.Column<Guid>(type: "TEXT", nullable: false),
                DurationMinutes = table.Column<int>(type: "INTEGER", nullable: false),
                Price = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false),
                MembershipPrice = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false),
                RewardPoints = table.Column<int>(type: "INTEGER", nullable: false),
                Audience = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                HideOnWebsite = table.Column<bool>(type: "INTEGER", nullable: false)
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
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                BranchId = table.Column<Guid>(type: "TEXT", nullable: false),
                AppointmentId = table.Column<Guid>(type: "TEXT", nullable: false),
                ServiceId = table.Column<Guid>(type: "TEXT", nullable: false),
                ProviderId = table.Column<Guid>(type: "TEXT", nullable: false),
                ServiceName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                ProviderName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                DurationMinutes = table.Column<int>(type: "INTEGER", nullable: false),
                Price = table.Column<decimal>(type: "TEXT", precision: 19, scale: 4, nullable: false),
                StartsAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                EndsAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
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
            unique: true);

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
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Employees_BranchId_Code",
            table: "Employees",
            columns: new[] { "BranchId", "Code" },
            unique: true);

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
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Services_BranchId_CategoryId",
            table: "Services",
            columns: new[] { "BranchId", "CategoryId" });

        migrationBuilder.CreateIndex(
            name: "IX_Services_BranchId_Code",
            table: "Services",
            columns: new[] { "BranchId", "Code" },
            unique: true);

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
