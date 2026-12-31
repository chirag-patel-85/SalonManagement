using Microsoft.EntityFrameworkCore;
using SalonManagement.Domain;
namespace SalonManagement.Infrastructure;

internal static class ClientModel
{
    public static void Configure(ModelBuilder builder)
    {
        builder.Entity<Client>(b =>
        {
            b.Property(x => x.ClientCode).HasMaxLength(50);
            b.Property(x => x.InviteCode).HasMaxLength(80);
            b.Property(x => x.SourceSystem).HasMaxLength(80).HasDefaultValue("salon-workspace");
            b.Property(x => x.SourceRecordId).HasMaxLength(200);
            b.Property(x => x.ImportedLastServices).HasMaxLength(4000);
            b.Property(x => x.ImportedLastProviders).HasMaxLength(2000);
            b.Property(x => x.ImportedLastBillAmount).HasPrecision(19, 4);
            b.HasIndex(x => new { x.BranchId, x.ClientCode }).IsUnique().HasFilter("[ClientCode] <> ''");
            b.HasIndex(x => new { x.BranchId, x.InviteCode }).IsUnique().HasFilter("[InviteCode] <> ''");
            b.HasIndex(x => new { x.BranchId, x.SourceSystem, x.SourceRecordId }).IsUnique().HasFilter("[SourceRecordId] IS NOT NULL");
            b.HasOne(x => x.AssignedEmployee).WithMany().HasForeignKey(x => new { x.BranchId, x.AssignedEmployeeId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.ImportBatch).WithMany().HasForeignKey(x => new { x.BranchId, x.ImportBatchId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<ClientImportBatch>(b =>
        {
            b.ToTable("ClientImportBatches"); b.Property(x => x.FileName).HasMaxLength(150); b.Property(x => x.UserId).HasMaxLength(450);
            b.HasIndex(x => new { x.BranchId, x.CommitRequestId }).IsUnique().HasFilter("[CommitRequestId] IS NOT NULL");
        });
    }
}
