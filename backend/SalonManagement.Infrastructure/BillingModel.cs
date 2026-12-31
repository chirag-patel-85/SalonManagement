using Microsoft.EntityFrameworkCore;
using SalonManagement.Domain;

namespace SalonManagement.Infrastructure;

internal static class BillingModel
{
    public static void Configure(ModelBuilder builder)
    {
        builder.Entity<Invoice>(b =>
        {
            b.ToTable("Invoices");
            b.HasIndex(x => new { x.BranchId, x.RequestId }).IsUnique();
            b.HasIndex(x => new { x.BranchId, x.Number }).IsUnique().HasFilter("[Number] <> ''");
            b.HasIndex(x => new { x.BranchId, x.ClientId, x.Status });
            b.HasIndex(x => new { x.BranchId, x.AppointmentId });
            b.Property(x => x.Number).HasMaxLength(80);
            b.Property(x => x.Status).HasMaxLength(20);
            b.Property(x => x.ClientName).HasMaxLength(120);
            b.Property(x => x.ClientPhone).HasMaxLength(30);
            b.Property(x => x.ClientAddress).HasMaxLength(500);
            b.Property(x => x.BranchName).HasMaxLength(120);
            b.Property(x => x.BranchAddress).HasMaxLength(300);
            b.Property(x => x.CurrencyCode).HasMaxLength(3);
            b.Property(x => x.TimeZoneId).HasMaxLength(80);
            b.Property(x => x.DiscountKind).HasMaxLength(10);
            b.Property(x => x.DiscountValue).HasPrecision(19, 2);
            b.Property(x => x.TaxPercent).HasPrecision(5, 2);
            b.Property(x => x.Notes).HasMaxLength(2000);
            b.Property(x => x.VoidReason).HasMaxLength(500);
            b.HasOne(x => x.Client).WithMany().HasForeignKey(x => new { x.BranchId, x.ClientId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Appointment).WithMany().HasForeignKey(x => new { x.BranchId, x.AppointmentId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<InvoiceLine>(b =>
        {
            b.HasKey(x => x.Id); b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Description).HasMaxLength(300);
            b.HasOne(x => x.Product).WithMany().HasForeignKey(x => new { x.BranchId, x.ProductId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            b.Property(x => x.ProviderName).HasMaxLength(120);
            b.HasOne(x => x.Invoice).WithMany(x => x.Lines).HasForeignKey(x => new { x.BranchId, x.InvoiceId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Service).WithMany().HasForeignKey(x => new { x.BranchId, x.ServiceId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<PaymentReceipt>(b =>
        {
            b.ToTable("PaymentReceipts");
            b.HasIndex(x => new { x.BranchId, x.RequestId }).IsUnique();
            b.HasIndex(x => new { x.BranchId, x.Number }).IsUnique();
            b.HasIndex(x => new { x.BranchId, x.ClientId });
            b.Property(x => x.Number).HasMaxLength(80);
            b.Property(x => x.ClientName).HasMaxLength(120);
            b.Property(x => x.ClientPhone).HasMaxLength(30);
            b.Property(x => x.BranchName).HasMaxLength(120);
            b.Property(x => x.CurrencyCode).HasMaxLength(3);
            b.Property(x => x.TimeZoneId).HasMaxLength(80);
            b.Property(x => x.Method).HasMaxLength(20);
            b.Property(x => x.Reference).HasMaxLength(120);
            b.Property(x => x.Notes).HasMaxLength(1000);
            b.Property(x => x.ReversalReason).HasMaxLength(500);
            b.HasOne(x => x.Client).WithMany().HasForeignKey(x => new { x.BranchId, x.ClientId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<PaymentAllocation>(b =>
        {
            b.HasKey(x => x.Id); b.Property(x => x.Id).ValueGeneratedNever();
            b.HasIndex(x => new { x.BranchId, x.RequestId }).IsUnique();
            b.Property(x => x.ReversalReason).HasMaxLength(600);
            b.HasOne(x => x.Invoice).WithMany(x => x.Allocations).HasForeignKey(x => new { x.BranchId, x.InvoiceId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.PaymentReceipt).WithMany(x => x.Allocations).HasForeignKey(x => new { x.BranchId, x.PaymentReceiptId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
