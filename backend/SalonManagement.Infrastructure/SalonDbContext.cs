using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SalonManagement.Domain;

namespace SalonManagement.Infrastructure;

public sealed class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public sealed class UserBranch
{
    public required string UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;
    public Guid BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
}

public sealed class WorkspaceSession
{
    public Guid Id { get; set; }
    public required string UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;
    public Guid? SelectedBranchId { get; set; }
    public Branch? SelectedBranch { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
}

public sealed class AuditEvent
{
    public long Id { get; set; }
    public required string UserId { get; set; }
    public Guid? BranchId { get; set; }
    public required string Action { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class SalonDbContext(DbContextOptions<SalonDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<ProductConsumption> ProductConsumptions => Set<ProductConsumption>();
    public DbSet<ConsumptionChange> ConsumptionChanges => Set<ConsumptionChange>();
    public DbSet<ConsumptionSubmission> ConsumptionSubmissions => Set<ConsumptionSubmission>();
    public DbSet<ConsumptionImportBatch> ConsumptionImportBatches => Set<ConsumptionImportBatch>();
    public DbSet<VendorImportBatch> VendorImportBatches => Set<VendorImportBatch>();
    public DbSet<ProductVendor> ProductVendors => Set<ProductVendor>();
    public DbSet<StockPurchase> StockPurchases => Set<StockPurchase>();
    public DbSet<StockPurchaseLine> StockPurchaseLines => Set<StockPurchaseLine>();
    public DbSet<ProductImportBatch> ProductImportBatches => Set<ProductImportBatch>();
    public DbSet<StockProduct> StockProducts => Set<StockProduct>();
    public DbSet<StockLot> StockLots => Set<StockLot>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<StockImportBatch> StockImportBatches => Set<StockImportBatch>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<UserBranch> UserBranches => Set<UserBranch>();
    public DbSet<WorkspaceSession> WorkspaceSessions => Set<WorkspaceSession>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<SalonService> Services => Set<SalonService>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<ClientImportBatch> ClientImportBatches => Set<ClientImportBatch>();
    public DbSet<Enquiry> Enquiries => Set<Enquiry>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentItem> AppointmentItems => Set<AppointmentItem>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<PaymentReceipt> PaymentReceipts => Set<PaymentReceipt>();
    public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ExpenseImportBatch> ExpenseImportBatches => Set<ExpenseImportBatch>();
    public DbSet<ServiceImportBatch> ServiceImportBatches => Set<ServiceImportBatch>();
    public DbSet<ServicePackage> ServicePackages => Set<ServicePackage>();
    public DbSet<PackageItem> PackageItems => Set<PackageItem>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<ServiceReminder> ServiceReminders => Set<ServiceReminder>();
    public DbSet<SalaryEntry> SalaryEntries => Set<SalaryEntry>();
    public DbSet<BranchSettings> BranchSettings => Set<BranchSettings>();
    public DbSet<BranchHoliday> BranchHolidays => Set<BranchHoliday>();
    public DbSet<ProviderCommission> ProviderCommissions => Set<ProviderCommission>();
    public DbSet<ProviderDocument> ProviderDocuments => Set<ProviderDocument>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        OperationsModel.Configure(builder);
        BillingModel.Configure(builder);
        ExpenseModel.Configure(builder);
        PackageModel.Configure(builder);
        ManagementModel.Configure(builder);
        ClientModel.Configure(builder);
        InventoryModel.Configure(builder);
        PurchasingModel.Configure(builder);
        ConsumptionModel.Configure(builder);
        builder.Entity<ApplicationUser>().Property(x => x.DisplayName).HasMaxLength(120);
        builder.Entity<Branch>(b =>
        {
            b.HasIndex(x => x.Code).IsUnique();
            b.Property(x => x.Code).HasMaxLength(30);
            b.Property(x => x.Name).HasMaxLength(120);
            b.Property(x => x.Address).HasMaxLength(300);
            b.Property(x => x.TimeZoneId).HasMaxLength(80);
            b.Property(x => x.CurrencyCode).HasMaxLength(3);
        });
        builder.Entity<UserBranch>(b =>
        {
            b.HasKey(x => new { x.UserId, x.BranchId });
            b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<WorkspaceSession>(b =>
        {
            b.HasIndex(x => new { x.UserId, x.ExpiresAtUtc });
            b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.SelectedBranch).WithMany().HasForeignKey(x => x.SelectedBranchId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AuditEvent>(b =>
        {
            b.Property(x => x.UserId).HasMaxLength(450);
            b.Property(x => x.Action).HasMaxLength(80);
            b.HasIndex(x => new { x.BranchId, x.OccurredAtUtc });
        });
    }
}
