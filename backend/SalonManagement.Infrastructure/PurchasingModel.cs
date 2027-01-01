using Microsoft.EntityFrameworkCore;
using SalonManagement.Domain;
namespace SalonManagement.Infrastructure;
internal static class PurchasingModel
{
    public static void Configure(ModelBuilder builder) {
        builder.Entity<ProductVendor>(b => {
            b.ToTable("ProductVendors"); b.Property(x => x.Name).HasMaxLength(200); b.Property(x => x.Phone).HasMaxLength(30); b.Property(x => x.NormalizedPhone).HasMaxLength(15); b.Property(x => x.GstNumber).HasMaxLength(30);
            b.HasIndex(x => new { x.BranchId, x.NormalizedPhone }).IsUnique();
            b.Property(x => x.Email).HasMaxLength(254); b.Property(x => x.Address).HasMaxLength(1000); b.Property(x => x.CompanyDetails).HasMaxLength(4000);
            b.Property(x => x.SourceSystem).HasMaxLength(80).HasDefaultValue("salon-workspace"); b.Property(x => x.SourceRecordId).HasMaxLength(200); b.Property(x => x.SourceMetadataJson).HasDefaultValue("{}");
            b.HasIndex(x => new { x.BranchId, x.SourceSystem, x.SourceRecordId }).IsUnique().HasFilter("[SourceRecordId] IS NOT NULL");
        });
        builder.Entity<VendorImportBatch>(b => {
            b.ToTable("VendorImportBatches"); b.Property(x => x.FileName).HasMaxLength(150); b.Property(x => x.UserId).HasMaxLength(450);
            b.HasIndex(x => new { x.BranchId, x.RequestId }).IsUnique().HasFilter("[RequestId] IS NOT NULL");
        });
        builder.Entity<StockPurchase>(b => {
            b.ToTable("StockPurchases"); b.Property(x => x.VendorName).HasMaxLength(200); b.Property(x => x.VendorPhone).HasMaxLength(30); b.Property(x => x.VendorGstNumber).HasMaxLength(30);
            b.Property(x => x.InvoiceNumber).HasMaxLength(100); b.Property(x => x.NormalizedInvoiceNumber).HasMaxLength(100); b.Property(x => x.CurrencyCode).HasMaxLength(3);
            b.Property(x => x.DiscountKind).HasMaxLength(10); b.Property(x => x.DiscountValue).HasPrecision(19, 2); b.Property(x => x.TaxPercent).HasPrecision(5, 2);
            b.Property(x => x.PaymentMethod).HasMaxLength(20); b.Property(x => x.PaymentReference).HasMaxLength(120); b.Property(x => x.Notes).HasMaxLength(2000);
            b.HasIndex(x => new { x.BranchId, x.RequestId }).IsUnique(); b.HasIndex(x => new { x.BranchId, x.VendorId, x.NormalizedInvoiceNumber }).IsUnique();
            b.HasOne(x => x.Vendor).WithMany().HasForeignKey(x => new { x.BranchId, x.VendorId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<StockPurchaseLine>(b => {
            b.HasKey(x => x.Id); b.Property(x => x.Id).ValueGeneratedNever(); b.HasAlternateKey(x => new { x.BranchId, x.Id });
            b.Property(x => x.ProductName).HasMaxLength(300); b.Property(x => x.Unit).HasMaxLength(20); b.Property(x => x.LotNumber).HasMaxLength(100);
            b.Property(x => x.Volume).HasPrecision(28, 12); b.Property(x => x.Quantity).HasPrecision(28, 12);
            b.HasIndex(x => new { x.BranchId, x.PurchaseId, x.Position }).IsUnique();
            b.HasOne(x => x.Purchase).WithMany(x => x.Lines).HasForeignKey(x => new { x.BranchId, x.PurchaseId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Product).WithMany().HasForeignKey(x => new { x.BranchId, x.ProductId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<StockLot>().HasOne(x => x.PurchaseLine).WithMany().HasForeignKey(x => new { x.BranchId, x.PurchaseLineId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<StockMovement>().HasOne(x => x.Purchase).WithMany().HasForeignKey(x => new { x.BranchId, x.PurchaseId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
