using Microsoft.EntityFrameworkCore;
using SalonManagement.Domain;
namespace SalonManagement.Infrastructure;

internal static class ManagementModel
{
    public static void Configure(ModelBuilder b)
    {
        b.Entity<Coupon>(x => { x.ToTable("Coupons"); x.Property(p => p.Code).HasMaxLength(40); x.Property(p => p.DiscountType).HasMaxLength(10); x.HasIndex(p => new { p.BranchId, p.Code }).IsUnique(); });
        b.Entity<Membership>(x => { x.ToTable("Memberships"); x.Property(p => p.Name).HasMaxLength(120); x.Property(p => p.NormalizedName).HasMaxLength(120); x.Property(p => p.Condition).HasMaxLength(3); x.Property(p => p.ServiceDiscountType).HasMaxLength(10); x.Property(p => p.ProductDiscountType).HasMaxLength(10); x.Property(p => p.PackageDiscountType).HasMaxLength(10); x.HasIndex(p => new { p.BranchId, p.NormalizedName }).IsUnique(); });
        b.Entity<ServiceReminder>(x => { x.ToTable("ServiceReminders"); x.Property(p => p.Message).HasMaxLength(2000); x.HasIndex(p => new { p.BranchId, p.ServiceId }).IsUnique(); x.HasOne(p => p.Service).WithMany().HasForeignKey(p => new { p.BranchId, p.ServiceId }).HasPrincipalKey(p => new { p.BranchId, p.Id }).OnDelete(DeleteBehavior.Restrict); });
        b.Entity<SalaryEntry>(x => { x.ToTable("SalaryEntries"); x.Property(p => p.EmployeeName).HasMaxLength(120); x.Property(p => p.EmployeeKind).HasMaxLength(20); x.Property(p => p.SalaryType).HasMaxLength(20); x.Property(p => p.Comments).HasMaxLength(2000); x.HasIndex(p => new { p.BranchId, p.RequestId }).IsUnique(); x.HasOne(p => p.Employee).WithMany().HasForeignKey(p => new { p.BranchId, p.EmployeeId }).HasPrincipalKey(p => new { p.BranchId, p.Id }).OnDelete(DeleteBehavior.Restrict); });
        b.Entity<BranchSettings>(x => { x.ToTable("BranchSettings"); x.HasIndex(p => p.BranchId).IsUnique(); });
        b.Entity<BranchHoliday>(x => { x.ToTable("BranchHolidays"); x.Property(p => p.Description).HasMaxLength(200); x.HasIndex(p => new { p.BranchId, p.Date }).IsUnique(); });
        b.Entity<ProviderCommission>(x => { x.ToTable("ProviderCommissions"); x.HasIndex(p => new { p.BranchId, p.EmployeeId, p.ServiceId }).IsUnique(); x.HasOne(p => p.Employee).WithMany().HasForeignKey(p => new { p.BranchId, p.EmployeeId }).HasPrincipalKey(p => new { p.BranchId, p.Id }).OnDelete(DeleteBehavior.Restrict); x.HasOne(p => p.Service).WithMany().HasForeignKey(p => new { p.BranchId, p.ServiceId }).HasPrincipalKey(p => new { p.BranchId, p.Id }).OnDelete(DeleteBehavior.Restrict); });
        b.Entity<ProviderDocument>(x => { x.ToTable("ProviderDocuments"); x.Property(p => p.Kind).HasMaxLength(10); x.Property(p => p.FileName).HasMaxLength(150); x.Property(p => p.ContentType).HasMaxLength(80); x.HasIndex(p => new { p.BranchId, p.EmployeeId, p.Kind }).IsUnique(); x.HasOne(p => p.Employee).WithMany().HasForeignKey(p => new { p.BranchId, p.EmployeeId }).HasPrincipalKey(p => new { p.BranchId, p.Id }).OnDelete(DeleteBehavior.Restrict); });
        b.Entity<Employee>(x => { x.Property(p => p.ProviderType).HasMaxLength(100); x.Property(p => p.EmergencyPhone).HasMaxLength(30); x.Property(p => p.EmergencyPerson).HasMaxLength(120); x.Property(p => p.Address).HasMaxLength(500); x.Property(p => p.Gender).HasMaxLength(20); x.Property(p => p.AttendanceId).HasMaxLength(40); x.Property(p => p.AccountUserId).HasMaxLength(450); x.HasOne<ApplicationUser>().WithMany().HasForeignKey(p => p.AccountUserId).OnDelete(DeleteBehavior.Restrict); x.HasIndex(p => p.AccountUserId).IsUnique().HasFilter("[AccountUserId] IS NOT NULL"); });
        b.Entity<Branch>(x => { x.Property(p => p.ProfileVersion).IsConcurrencyToken(); x.Property(p => p.SalonName).HasMaxLength(120); x.Property(p => p.Phone).HasMaxLength(30); x.Property(p => p.Email).HasMaxLength(256); x.Property(p => p.Website).HasMaxLength(300); x.Property(p => p.GstNumber).HasMaxLength(30); x.Property(p => p.LogoContentType).HasMaxLength(80); });
        foreach (var entity in new[] { typeof(Coupon), typeof(Membership), typeof(SalaryEntry), typeof(BranchSettings), typeof(ProviderCommission), typeof(Employee) })
            foreach (var property in b.Entity(entity).Metadata.GetProperties().Where(x => x.ClrType == typeof(decimal))) { property.SetPrecision(19); property.SetScale(4); }
    }
}
