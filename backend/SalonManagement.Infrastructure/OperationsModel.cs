using Microsoft.EntityFrameworkCore;
using SalonManagement.Domain;

namespace SalonManagement.Infrastructure;

internal static class OperationsModel
{
    public static void Configure(ModelBuilder builder)
    {
        builder.Entity<BranchRecord>().UseTpcMappingStrategy();
        builder.Entity<BranchRecord>().HasKey(x => x.Id);
        builder.Entity<BranchRecord>().Property(x => x.Id).ValueGeneratedNever();
        builder.Entity<BranchRecord>().HasAlternateKey(x => new { x.BranchId, x.Id });
        builder.Entity<BranchRecord>().Property(x => x.Version).IsConcurrencyToken();
        builder.Entity<BranchRecord>().HasIndex(x => new { x.BranchId, x.IsActive });
        builder.Entity<BranchRecord>().HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ServiceCategory>(b =>
        {
            b.ToTable("ServiceCategories");
            b.Property(x => x.Name).HasMaxLength(100);
            b.Property(x => x.NormalizedName).HasMaxLength(100);
            b.HasIndex(x => new { x.BranchId, x.NormalizedName }).IsUnique();
            b.HasOne(x => x.ImportBatch).WithMany().HasForeignKey(x => new { x.BranchId, x.ImportBatchId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<SalonService>(b =>
        {
            b.ToTable("Services");
            b.Property(x => x.Name).HasMaxLength(120);
            b.Property(x => x.Code).HasMaxLength(30);
            b.Property(x => x.Audience).HasMaxLength(20);
            b.Property(x => x.Price).HasPrecision(19, 4);
            b.Property(x => x.MembershipPrice).HasPrecision(19, 4);
            b.HasIndex(x => new { x.BranchId, x.Code }).IsUnique();
            b.Property(x => x.SourceSystem).HasMaxLength(80);
            b.Property(x => x.SourceRecordId).HasMaxLength(200);
            b.HasIndex(x => new { x.BranchId, x.SourceSystem, x.SourceRecordId }).IsUnique().HasFilter("[SourceRecordId] IS NOT NULL");
            b.HasOne(x => x.ImportBatch).WithMany().HasForeignKey(x => new { x.BranchId, x.ImportBatchId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Category).WithMany().HasForeignKey(x => new { x.BranchId, x.CategoryId })
                .HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Employee>(b =>
        {
            b.ToTable("Employees");
            b.Property(x => x.Name).HasMaxLength(120);
            b.Property(x => x.Code).HasMaxLength(30);
            b.Property(x => x.Kind).HasMaxLength(20);
            b.Property(x => x.Phone).HasMaxLength(30);
            b.Property(x => x.Email).HasMaxLength(256);
            b.Property(x => x.Department).HasMaxLength(80);
            b.Property(x => x.Speciality).HasMaxLength(120);
            b.Property(x => x.WorkingDays).HasMaxLength(20);
            b.HasIndex(x => new { x.BranchId, x.Code }).IsUnique();
        });
        builder.Entity<ServiceImportBatch>(b =>
        {
            b.ToTable("ServiceImportBatches");
            b.Property(x => x.FileName).HasMaxLength(150);
            b.Property(x => x.UserId).HasMaxLength(450);
            b.HasIndex(x => new { x.BranchId, x.CommitRequestId }).IsUnique().HasFilter("[CommitRequestId] IS NOT NULL");
        });
        builder.Entity<Client>(b =>
        {
            b.ToTable("Clients");
            b.Property(x => x.Name).HasMaxLength(120);
            b.Property(x => x.Phone).HasMaxLength(30);
            b.Property(x => x.NormalizedPhone).HasMaxLength(20);
            b.Property(x => x.Email).HasMaxLength(256);
            b.Property(x => x.Address).HasMaxLength(500);
            b.Property(x => x.Gender).HasMaxLength(20);
            b.Property(x => x.Source).HasMaxLength(60);
            b.Property(x => x.Notes).HasMaxLength(2000);
            b.HasIndex(x => new { x.BranchId, x.NormalizedPhone }).IsUnique();
            b.HasIndex(x => new { x.BranchId, x.Name });
        });
        builder.Entity<Enquiry>(b =>
        {
            b.ToTable("Enquiries");
            b.Property(x => x.Name).HasMaxLength(120);
            b.Property(x => x.Phone).HasMaxLength(30);
            b.Property(x => x.Email).HasMaxLength(256);
            b.Property(x => x.Subject).HasMaxLength(300);
            b.Property(x => x.Response).HasMaxLength(2000);
            b.Property(x => x.Temperature).HasMaxLength(10);
            b.Property(x => x.Status).HasMaxLength(20);
            b.Property(x => x.Source).HasMaxLength(60);
            b.HasIndex(x => new { x.BranchId, x.FollowUpOn, x.Status });
            b.HasOne(x => x.AssignedEmployee).WithMany().HasForeignKey(x => new { x.BranchId, x.AssignedEmployeeId })
                .HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Client).WithMany().HasForeignKey(x => new { x.BranchId, x.ClientId })
                .HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Appointment>(b =>
        {
            b.ToTable("Appointments");
            b.Property(x => x.Status).HasMaxLength(20);
            b.Property(x => x.Source).HasMaxLength(60);
            b.Property(x => x.Notes).HasMaxLength(2000);
            b.Property(x => x.Total).HasPrecision(19, 4);
            b.HasIndex(x => new { x.BranchId, x.StartsAtUtc, x.Status });
            b.HasIndex(x => new { x.BranchId, x.RequestId }).IsUnique();
            b.HasOne(x => x.Client).WithMany().HasForeignKey(x => new { x.BranchId, x.ClientId })
                .HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AppointmentItem>(b =>
        {
            b.ToTable("AppointmentItems");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.ServiceName).HasMaxLength(120);
            b.Property(x => x.ProviderName).HasMaxLength(120);
            b.Property(x => x.Price).HasPrecision(19, 4);
            b.HasIndex(x => new { x.BranchId, x.ProviderId, x.StartsAtUtc, x.EndsAtUtc });
            b.HasOne(x => x.Appointment).WithMany(x => x.Items).HasForeignKey(x => new { x.BranchId, x.AppointmentId })
                .HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Service).WithMany().HasForeignKey(x => new { x.BranchId, x.ServiceId })
                .HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Provider).WithMany().HasForeignKey(x => new { x.BranchId, x.ProviderId })
                .HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
