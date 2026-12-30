using Microsoft.EntityFrameworkCore;
using SalonManagement.Domain;

namespace SalonManagement.Infrastructure;

internal static class ExpenseModel
{
    public static void Configure(ModelBuilder builder)
    {
        builder.Entity<Expense>(b =>
        {
            b.ToTable("Expenses");
            b.Property(x => x.Type).HasMaxLength(120);
            b.Property(x => x.PaymentMode).HasMaxLength(40);
            b.Property(x => x.Recipient).HasMaxLength(120);
            b.Property(x => x.PaidBy).HasMaxLength(120);
            b.Property(x => x.Description).HasMaxLength(2000);
            b.Property(x => x.CurrencyCode).HasMaxLength(3);
            b.Property(x => x.RecordedByUserId).HasMaxLength(450);
            b.Property(x => x.SourceSystem).HasMaxLength(80);
            b.Property(x => x.SourceRecordId).HasMaxLength(200);
            b.Property(x => x.SourceFileName).HasMaxLength(150);
            b.Property(x => x.MatchFingerprint).HasMaxLength(64);
            b.Property(x => x.ContentFingerprint).HasMaxLength(64);
            b.HasIndex(x => new { x.BranchId, x.SpentOn });
            b.HasIndex(x => new { x.BranchId, x.RequestId }).IsUnique();
            b.HasIndex(x => new { x.BranchId, x.SourceSystem, x.SourceRecordId }).IsUnique();
            b.HasIndex(x => new { x.BranchId, x.MatchFingerprint });
            b.HasOne(x => x.ImportBatch).WithMany().HasForeignKey(x => new { x.BranchId, x.ImportBatchId }).HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<ExpenseImportBatch>(b =>
        {
            b.ToTable("ExpenseImportBatches");
            b.Property(x => x.FileName).HasMaxLength(150);
            b.Property(x => x.FileFingerprint).HasMaxLength(64);
            b.Property(x => x.SourceSystem).HasMaxLength(80);
            b.Property(x => x.PreviewedByUserId).HasMaxLength(450);
            b.HasIndex(x => new { x.BranchId, x.CommitRequestId }).IsUnique().HasFilter("[CommitRequestId] IS NOT NULL");
        });
    }
}
