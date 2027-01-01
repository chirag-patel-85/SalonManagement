using Microsoft.EntityFrameworkCore;
using SalonManagement.Domain;
namespace SalonManagement.Infrastructure;

internal static class ConsumptionModel
{
    public static void Configure(ModelBuilder builder)
    {
        builder.Entity<ProductConsumption>(b => {
            b.ToTable("ProductConsumptions"); b.Property(x => x.ProductName).HasMaxLength(300); b.Property(x => x.ProviderName).HasMaxLength(120); b.Property(x => x.ProviderCode).HasMaxLength(30);
            b.Property(x => x.Quantity).HasPrecision(28, 12); b.Property(x => x.PackQuantity).HasPrecision(28, 12); b.Property(x => x.PackSize).HasPrecision(28, 12);
            b.Property(x => x.QuantityKind).HasMaxLength(20); b.Property(x => x.Unit).HasMaxLength(20); b.Property(x => x.Remarks).HasMaxLength(2000);
            b.Property(x => x.AssignedBy).HasMaxLength(200); b.Property(x => x.RecordedByUserId).HasMaxLength(450); b.Property(x => x.ChangeReason).HasMaxLength(500);
            b.Property(x => x.SourceSystem).HasMaxLength(80); b.Property(x => x.SourceRecordId).HasMaxLength(200); b.Property(x => x.ImportFingerprint).HasMaxLength(64);
            b.HasIndex(x => new { x.BranchId, x.SourceSystem, x.SourceRecordId }).IsUnique().HasFilter("[SourceRecordId] IS NOT NULL");
            b.HasIndex(x => new { x.BranchId, x.ConsumedAtUtc });
            b.HasOne(x => x.Product).WithMany().HasForeignKey(x => new { x.BranchId, x.ProductId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Provider).WithMany().HasForeignKey(x => new { x.BranchId, x.ProviderId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<ConsumptionSubmission>(b => { b.ToTable("ConsumptionSubmissions"); b.HasIndex(x => new { x.BranchId, x.RequestId }).IsUnique(); });
        builder.Entity<ConsumptionChange>(b => { b.ToTable("ConsumptionChanges"); b.Property(x => x.Reason).HasMaxLength(500); b.Property(x => x.UserId).HasMaxLength(450); b.HasIndex(x => new { x.BranchId, x.ConsumptionId, x.Revision }).IsUnique(); b.HasOne(x => x.Consumption).WithMany().HasForeignKey(x => new { x.BranchId, x.ConsumptionId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict); });
        builder.Entity<ConsumptionImportBatch>(b => { b.ToTable("ConsumptionImportBatches"); b.Property(x => x.FileName).HasMaxLength(150); b.Property(x => x.UserId).HasMaxLength(450); b.HasIndex(x => new { x.BranchId, x.RequestId }).IsUnique().HasFilter("[RequestId] IS NOT NULL"); });
        builder.Entity<StockMovement>().HasOne(x => x.Consumption).WithMany().HasForeignKey(x => new { x.BranchId, x.ConsumptionId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
