using System.ComponentModel.DataAnnotations;
namespace SalonManagement.Application;
public sealed record PurchaseLineInput(Guid ProductId, Guid ProductVersion,
    [property: Range(typeof(decimal), "0.000000000001", "1000000000")] decimal Quantity,
    [property: Range(typeof(decimal), "0", "1000000000")] decimal UnitPrice,
    [property: Range(typeof(decimal), "0", "1000000000")] decimal SalePrice,
    [property: Range(typeof(decimal), "0", "1000000000")] decimal? Mrp = null, DateOnly? ExpiresOn = null,
    [property: MaxLength(100)] string LotNumber = "");
public sealed record PurchaseInput(Guid RequestId,
    [property: Required, MinLength(1), MaxLength(100)] List<PurchaseLineInput> Lines,
    [property: Required, MaxLength(100)] string InvoiceNumber, DateOnly PurchasedOn,
    Guid? VendorId = null, Guid? VendorVersion = null,
    [property: MaxLength(200)] string VendorName = "", [property: MaxLength(30)] string VendorPhone = "", [property: MaxLength(30)] string VendorGstNumber = "",
    string DiscountKind = "Percent", [property: Range(typeof(decimal), "0", "1000000000")] decimal DiscountValue = 0,
    [property: Range(typeof(decimal), "0", "100")] decimal TaxPercent = 0,
    [property: Range(typeof(decimal), "0", "1000000000")] decimal Shipping = 0,
    [property: Range(typeof(decimal), "0", "1000000000")] decimal AmountPaid = 0, string PaymentMethod = "Cash",
    [property: MaxLength(120)] string PaymentReference = "", [property: MaxLength(2000)] string Notes = "", bool UpdateProductPrices = false);

public sealed record VendorInput([property: Required, MaxLength(200)] string Name,
    [property: Required, MaxLength(30)] string Phone,
    [property: MaxLength(254)] string Email = "", [property: MaxLength(1000)] string Address = "",
    [property: MaxLength(30)] string GstNumber = "", [property: MaxLength(4000)] string CompanyDetails = "", bool IsActive = true, Guid? Version = null);
public sealed record VendorFileInput([property: Required, MaxLength(150)] string FileName,
    [property: Required, MaxLength(7000000)] string Content,
    [property: Required, MaxLength(80)] string SourceSystem = "legacy-vendors", string? SheetName = null,
    bool UpdateMatched = false, bool AllowBranchRemap = false);
