using Microsoft.EntityFrameworkCore;
using SalonManagement.Domain;

namespace SalonManagement.Infrastructure;

internal static class InventoryModel
{
    public static void Configure(ModelBuilder builder)
    {
        builder.Entity<StockProduct>(b => {
            b.ToTable("StockProducts"); b.Property(x => x.Name).HasMaxLength(300); b.Property(x => x.NormalizedName).HasMaxLength(300);
            b.Property(x => x.Unit).HasMaxLength(20); b.Property(x => x.PackSize).HasPrecision(28, 12);
            b.HasIndex(x => new { x.BranchId, x.NormalizedName }).IsUnique();
            b.Property(x => x.Barcode).HasMaxLength(100); b.Property(x => x.NormalizedBarcode).HasMaxLength(100);
            b.Property(x => x.SourceSystem).HasMaxLength(80).HasDefaultValue("salon-workspace"); b.Property(x => x.SourceRecordId).HasMaxLength(200);
            b.HasIndex(x => new { x.BranchId, x.NormalizedBarcode }).IsUnique().HasFilter("[NormalizedBarcode] IS NOT NULL");
            b.HasIndex(x => new { x.BranchId, x.SourceSystem, x.SourceRecordId }).IsUnique().HasFilter("[SourceRecordId] IS NOT NULL");
        });
        builder.Entity<ProductImportBatch>(b => {
            b.ToTable("ProductImportBatches"); b.Property(x => x.FileName).HasMaxLength(150); b.Property(x => x.UserId).HasMaxLength(450);
            b.HasIndex(x => new { x.BranchId, x.RequestId }).IsUnique().HasFilter("[RequestId] IS NOT NULL");
        });
        builder.Entity<StockLot>(b => {
            b.ToTable("StockLots"); b.Property(x => x.LotNumber).HasMaxLength(100); b.Property(x => x.SourceSystem).HasMaxLength(80);
            b.Property(x => x.SourceId).HasMaxLength(200); b.Property(x => x.ImportFingerprint).HasMaxLength(64);
            b.Property(x => x.OpeningQuantity).HasPrecision(28, 12); b.Property(x => x.RemainingQuantity).HasPrecision(28, 12);
            b.HasIndex(x => new { x.BranchId, x.SourceSystem, x.SourceId }).IsUnique();
            b.HasIndex(x => new { x.BranchId, x.ProductId, x.ExpiresOn });
            b.HasOne(x => x.Product).WithMany().HasForeignKey(x => new { x.BranchId, x.ProductId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<StockMovement>(b => {
            b.ToTable("StockMovements"); b.Property(x => x.Kind).HasMaxLength(40); b.Property(x => x.Reference).HasMaxLength(200); b.Property(x => x.Party).HasMaxLength(200);
            b.Property(x => x.DeltaQuantity).HasPrecision(28, 12); b.HasIndex(x => new { x.BranchId, x.LotId, x.CreatedAtUtc });
            b.HasOne(x => x.Lot).WithMany().HasForeignKey(x => new { x.BranchId, x.LotId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Invoice).WithMany().HasForeignKey(x => new { x.BranchId, x.InvoiceId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<StockImportBatch>(b => {
            b.ToTable("StockImportBatches"); b.Property(x => x.FileName).HasMaxLength(150); b.Property(x => x.UserId).HasMaxLength(450);
            b.HasIndex(x => new { x.BranchId, x.RequestId }).IsUnique().HasFilter("[RequestId] IS NOT NULL");
        });
    }
}
