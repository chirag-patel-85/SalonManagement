using Microsoft.EntityFrameworkCore;
using SalonManagement.Domain;

namespace SalonManagement.Infrastructure;

internal static class PackageModel
{
    public static void Configure(ModelBuilder builder)
    {
        builder.Entity<ServicePackage>(b =>
        {
            b.ToTable("ServicePackages");
            b.Property(x => x.Name).HasMaxLength(120);
            b.Property(x => x.NormalizedName).HasMaxLength(120);
            b.Property(x => x.Price).HasPrecision(19, 4);
            b.HasIndex(x => new { x.BranchId, x.NormalizedName }).IsUnique();
        });
        builder.Entity<PackageItem>(b =>
        {
            b.ToTable("PackageItems");
            b.Property(x => x.ServiceName).HasMaxLength(120);
            b.Property(x => x.CategoryName).HasMaxLength(100);
            b.Property(x => x.UnitPrice).HasPrecision(19, 4);
            b.HasIndex(x => new { x.BranchId, x.PackageId, x.Position }).IsUnique();
            b.HasOne(x => x.Package).WithMany(x => x.Items).HasForeignKey(x => new { x.BranchId, x.PackageId })
                .HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Service).WithMany().HasForeignKey(x => new { x.BranchId, x.ServiceId })
                .HasPrincipalKey(x => new { x.BranchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
