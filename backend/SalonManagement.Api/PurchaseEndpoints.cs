using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalonManagement.Application;
using SalonManagement.Domain;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;
namespace SalonManagement.Api;

internal static class PurchaseEndpoints
{
    const decimal Limit = 1000000000m;
    static decimal Money(long value) => value / 100m;
    static long Minor(decimal value) { Check(value >= 0 && value <= Limit, "Purchase amounts must be between zero and 1,000,000,000."); return (long)decimal.Round(value * 100, 0, MidpointRounding.AwayFromZero); }
    static void Exact(decimal value) => Check(decimal.Round(value, 2) == value, "Prices, payments and percentages support two decimal places.");
    static object VendorView(ProductVendor v) => new { v.Id, v.Version, v.Name, v.Phone, v.GstNumber };
    public static void MapPurchases(this WebApplication app) {
        var r = app.MapGroup("/api/purchases").RequireAuthorization(p => p.RequireRole(Roles.Owner)).AddEndpointFilter(Filter);
        r.MapGet("/vendors", Vendors);
        r.MapGet("/vendors/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) => Results.Ok(VendorView(await Find<ProductVendor>(db, Branch(c).Id, id))));
        r.MapGet("/", List);
        r.MapGet("/{id:guid}", async (Guid id, HttpContext c, SalonDbContext db) => Results.Ok(View(await Load(db, Branch(c).Id, id))));
        r.MapPost("/quote", async (PurchaseInput input, HttpContext c, SalonDbContext db) => { var (purchase, _) = await Prepare(input, c, db); return Results.Ok(View(purchase)); });
        r.MapPost("/", Create);
    }
    static async Task<StockPurchase> Load(SalonDbContext db, Guid branch, Guid id) => await db.StockPurchases.AsNoTracking().Include(x => x.Lines).SingleOrDefaultAsync(x => x.BranchId == branch && x.Id == id) ?? throw new OperationFailure(404, "Purchase not found in this branch.");
    static object View(StockPurchase p) => new { p.Id, p.Version, p.RequestId, p.VendorId, p.VendorName, p.VendorPhone, p.VendorGstNumber, p.InvoiceNumber, p.PurchasedOn, p.CurrencyCode,
        p.DiscountKind, p.DiscountValue, p.TaxPercent, subtotal = Money(p.SubtotalMinor), discount = Money(p.DiscountMinor), tax = Money(p.TaxMinor), shipping = Money(p.ShippingMinor), total = Money(p.TotalMinor), amountPaid = Money(p.PaidMinor), due = Money(Math.Max(0, p.TotalMinor - p.PaidMinor)), credit = Money(Math.Max(0, p.PaidMinor - p.TotalMinor)),
        p.PaymentMethod, p.PaymentReference, p.Notes, p.UpdatedProductPrices, p.CreatedAtUtc, lines = p.Lines.OrderBy(x => x.Position).Select(x => new { x.Id, x.ProductId, x.ProductName, x.Volume, x.Unit, x.Quantity, mrp = x.MrpMinor / 100m, unitPrice = Money(x.UnitPriceMinor), salePrice = Money(x.SalePriceMinor), total = Money(x.TotalMinor), x.ExpiresOn, x.LotNumber }) };
    static async Task<IResult> Vendors(string? q, int? page, int? pageSize, HttpContext c, SalonDbContext db) {
        var query = db.ProductVendors.AsNoTracking().Where(x => x.BranchId == Branch(c).Id && x.IsActive);
        if (!string.IsNullOrWhiteSpace(q)) { var text = q.Trim().ToUpperInvariant(); query = query.Where(x => x.Name.ToUpper().Contains(text) || x.Phone.Contains(text) || x.NormalizedPhone.Contains(text)); }
        var (number, size) = Paging(page, pageSize); var count = await query.CountAsync(); var items = await query.OrderBy(x => x.Name).ThenBy(x => x.Id).Skip((number - 1) * size).Take(size).ToListAsync();
        return Results.Ok(new PageResult<object>(items.Select(VendorView).ToList(), count, number, size));
    }
    internal static async Task<IResult> List(string? q, Guid? vendorId, int? page, int? pageSize, HttpContext c, SalonDbContext db) {
        var query = db.StockPurchases.AsNoTracking().Where(x => x.BranchId == Branch(c).Id);
        if (vendorId != null) query = query.Where(x => x.VendorId == vendorId);
        if (!string.IsNullOrWhiteSpace(q)) { var text = q.Trim().ToUpperInvariant(); query = query.Where(x => x.InvoiceNumber.ToUpper().Contains(text) || x.VendorName.ToUpper().Contains(text) || x.VendorPhone.Contains(text)); }
        var (number, size) = Paging(page, pageSize); var count = await query.CountAsync(); var items = await query.OrderByDescending(x => x.PurchasedOn).ThenByDescending(x => x.CreatedAtUtc).ThenBy(x => x.Id).Skip((number - 1) * size).Take(size).ToListAsync();
        return Results.Ok(new { items = items.Select(p => new { p.Id, p.InvoiceNumber, p.VendorName, p.VendorPhone, p.PurchasedOn, total = Money(p.TotalMinor), amountPaid = Money(p.PaidMinor), due = Money(Math.Max(0, p.TotalMinor - p.PaidMinor)), credit = Money(Math.Max(0, p.PaidMinor - p.TotalMinor)), p.CurrencyCode }), total = count, page = number, pageSize = size });
    }
    static async Task<(StockPurchase Purchase, ProductVendor Vendor)> Prepare(PurchaseInput input, HttpContext c, SalonDbContext db) {
        Validate(input); Check(input.RequestId != Guid.Empty, "A request ID is required."); Check(Clean(input.InvoiceNumber).Length > 0, "Enter the vendor invoice number.");
        var b = Branch(c); Check(input.PurchasedOn.Year >= 1900 && input.PurchasedOn <= StockEndpoints.Today(b), "Purchase date must be between 1900 and today in this branch.");
        Choice(input.DiscountKind, "Percent", "Fixed"); Choice(input.PaymentMethod, "Cash", "Card", "UPI", "BankTransfer", "Other");
        Exact(input.DiscountValue); Exact(input.TaxPercent); Exact(input.Shipping); Exact(input.AmountPaid);
        Check(input.AmountPaid == 0 || input.PaymentMethod == "Cash" || Clean(input.PaymentReference).Length > 0, "Enter a payment reference for a non-cash payment.");
        ProductVendor vendor;
        if (input.VendorId != null) { vendor = await Find<ProductVendor>(db, b.Id, input.VendorId.Value); Version(vendor, input.VendorVersion); Check(vendor.IsActive, "Choose an active vendor.", 409); }
        else { Check(Clean(input.VendorName).Length > 0, "Enter the new vendor name."); var phone = Phone(input.VendorPhone); Check(!await db.ProductVendors.AnyAsync(x => x.BranchId == b.Id && x.NormalizedPhone == phone), "This vendor contact already exists. Select it from autocomplete, or restore the archived vendor in Vendors.", 409); vendor = new ProductVendor { BranchId = b.Id, Name = Clean(input.VendorName), Phone = Clean(input.VendorPhone), NormalizedPhone = phone, GstNumber = Clean(input.VendorGstNumber) }; }
        var number = Clean(input.InvoiceNumber); var normalized = number.ToUpperInvariant(); Check(!await db.StockPurchases.AnyAsync(x => x.BranchId == b.Id && x.VendorId == vendor.Id && x.NormalizedInvoiceNumber == normalized), "This vendor invoice is already recorded.", 409);
        var p = new StockPurchase { BranchId = b.Id, RequestId = input.RequestId, VendorId = vendor.Id, Vendor = vendor, VendorName = vendor.Name, VendorPhone = vendor.Phone, VendorGstNumber = vendor.GstNumber, InvoiceNumber = number, NormalizedInvoiceNumber = normalized, PurchasedOn = input.PurchasedOn, CurrencyCode = b.CurrencyCode,
            DiscountKind = input.DiscountKind, DiscountValue = input.DiscountValue, TaxPercent = input.TaxPercent, ShippingMinor = Minor(input.Shipping), PaidMinor = Minor(input.AmountPaid), PaymentMethod = input.PaymentMethod, PaymentReference = Clean(input.PaymentReference), Notes = Clean(input.Notes), UpdatedProductPrices = input.UpdateProductPrices };
        foreach (var item in input.Lines) {
            Check(item != null, "Each product row is required."); Validate(item!); Exact(item!.UnitPrice); Exact(item.SalePrice); if (item.Mrp != null) Exact(item.Mrp.Value);
            Check(decimal.Round(item.Quantity, 12) == item.Quantity, "Quantity supports twelve decimal places."); Check(item.ExpiresOn == null || item.ExpiresOn >= input.PurchasedOn, "Expiry cannot precede the purchase date.");
            var product = await Find<StockProduct>(db, b.Id, item.ProductId); Version(product, item.ProductVersion); Check(product.IsActive, "Choose active products.", 409); Check(product.PackSize > 0 && product.Unit.Length > 0, "Resolve the product volume and unit before receiving stock.");
            p.Lines.Add(new StockPurchaseLine { BranchId = b.Id, PurchaseId = p.Id, Purchase = p, Position = p.Lines.Count, ProductId = product.Id, Product = product, ProductName = product.Name, Volume = product.PackSize, Unit = product.Unit, Quantity = item.Quantity, MrpMinor = item.Mrp == null ? product.MrpMinor : Minor(item.Mrp.Value), UnitPriceMinor = Minor(item.UnitPrice), SalePriceMinor = Minor(item.SalePrice), TotalMinor = Minor(item.UnitPrice * item.Quantity), ExpiresOn = item.ExpiresOn, LotNumber = Clean(item.LotNumber) });
        }
        if (input.UpdateProductPrices) foreach (var group in p.Lines.GroupBy(x => x.ProductId)) Check(group.Select(x => (x.MrpMinor, x.SalePriceMinor)).Distinct().Count() == 1, "Use consistent MRP/sale prices across rows of the same product when updating catalogue prices.");
        p.SubtotalMinor = Minor(p.Lines.Sum(x => Money(x.TotalMinor))); Check(input.DiscountKind != "Percent" || input.DiscountValue <= 100, "Percentage discount cannot exceed 100.");
        p.DiscountMinor = input.DiscountKind == "Fixed" ? Minor(input.DiscountValue) : Minor(Money(p.SubtotalMinor) * input.DiscountValue / 100); Check(p.DiscountMinor <= p.SubtotalMinor, "Discount cannot exceed subtotal.");
        p.TaxMinor = Minor(Money(p.SubtotalMinor - p.DiscountMinor) * input.TaxPercent / 100); p.TotalMinor = Minor(Money(p.SubtotalMinor - p.DiscountMinor + p.TaxMinor + p.ShippingMinor));
        return (p, vendor);
    }
    static async Task<IResult> Create(PurchaseInput input, HttpContext c, SalonDbContext db) {
        Validate(input); Check(input.RequestId != Guid.Empty, "A request ID is required."); var payload = JsonSerializer.Serialize(input); var b = Branch(c).Id; await using var tx = await LockSchedule(db, b);
        var prior = await db.StockPurchases.AsNoTracking().SingleOrDefaultAsync(x => x.BranchId == b && x.RequestId == input.RequestId);
        if (prior != null) { Check(prior.CreatePayload == payload, "This request ID belongs to another purchase submission.", 409); return Results.Ok(View(await Load(db, b, prior.Id))); }
        var (p, vendor) = await Prepare(input, c, db); p.CreatePayload = payload; if (input.VendorId == null) db.ProductVendors.Add(vendor); db.StockPurchases.Add(p);
        foreach (var line in p.Lines) {
            if (line.LotNumber.Length == 0) line.LotNumber = "PUR-" + line.Id.ToString("N");
            var lot = new StockLot { BranchId = b, ProductId = line.ProductId, PurchaseLineId = line.Id, PurchaseLine = line, OpeningQuantity = line.Quantity, RemainingQuantity = line.Quantity, PurchasePriceMinor = line.UnitPriceMinor, SalePriceMinor = line.SalePriceMinor, ExpiresOn = line.ExpiresOn, LotNumber = line.LotNumber.Length > 0 ? line.LotNumber : "PUR-" + line.Id.ToString("N"), SourceSystem = "purchases", SourceId = line.Id.ToString(), SourceMetadataJson = JsonSerializer.Serialize(new { purchaseId = p.Id, p.InvoiceNumber, p.PurchasedOn }) };
            db.StockLots.Add(lot); db.StockMovements.Add(new StockMovement { BranchId = b, LotId = lot.Id, Lot = lot, DeltaQuantity = line.Quantity, Kind = "Inventory purchase", PurchaseId = p.Id, Purchase = p, Reference = p.InvoiceNumber, Party = p.VendorName + " (" + p.VendorPhone + ")" });
            if (input.UpdateProductPrices) { line.Product.MrpMinor = line.MrpMinor; line.Product.SalePriceMinor = line.SalePriceMinor; Touch(line.Product); }
        }
        Audit(db, c, "stock.purchase-posted"); await db.SaveChangesAsync(); await tx.CommitAsync(); return Results.Created($"/api/purchases/{p.Id}", View(p));
    }
}
