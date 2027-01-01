using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalonManagement.Application;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;
namespace SalonManagement.Api;

internal sealed record DailyReportQuery(DateOnly? From=null,DateOnly? To=null,string? Currency=null);
internal static class ReportEndpoints
{
    internal static readonly string[] Notes=[
        "Sales use invoice issue time; draft invoices are excluded. Voids reduce sales on the void date. Payment reversals reduce collections on their reversal date; these are recorded corrections, not bank refunds.",
        "Total collection counts each receipt once, by its recorded method. Applying existing advances changes allocations and dues but creates no new collection. Bill payments, prior-bill payments and new advances are receipt classifications, not extra collections to add again.",
        "Pending payment and unused advance are branch closing balances at each day end (today: report generation time). Their footer values are the final day's balances, never the sum of daily balances.",
        "Package/membership/wallet sales, appointment-specific advances, inclusive tax, reward redemption and separate Cheque/Paytm/e-wallet/PhonePe/GPay amounts are not recorded by current billing and are unavailable. UPI is reported together; free-text references are not used to guess payment apps.",
        "Dates use the selected branch timezone. Each report includes one currency. Sales, collections and closing balances can differ because of advances, delayed payments and corrections. Exports are reports, not transaction-import files."
    ];
    public static void MapReports(this WebApplication app) {
        var r=app.MapGroup("/api/reports").RequireAuthorization(p=>p.RequireRole(Roles.Owner)).AddEndpointFilter(Filter);
        r.MapGet("/daily", Summary);r.MapGet("/daily/details", Details);r.MapGet("/daily/export", Export);
        DaySummaryEndpoints.Map(r);
        BillingReportEndpoints.Map(r);
        ServiceProviderReportEndpoints.Map(r);
        ReceivedPendingReportEndpoints.Map(r);
        HistoryReportEndpoints.Map(r);
    }
    internal static (DateOnly From,DateOnly To) Range(DailyReportQuery q,HttpContext c) { var today=StockEndpoints.Today(Branch(c));var from=q.From??q.To??today;var to=q.To??q.From??today;Check(from>=new DateOnly(1900,1,1) && from<=to && to<=today,"Choose ordered dates between 1900 and today in the branch timezone.");Check(to.DayNumber-from.DayNumber<366,"Choose at most 366 inclusive days.");return(from,to); }
    internal static async Task<List<string>> CurrencyCodes(SalonDbContext db,SalonManagement.Domain.Branch b,DateTime asOf) {
        var expenses=await db.Expenses.Where(x=>x.BranchId==b.Id && x.IsActive && x.CreatedAtUtc<=asOf).Select(x=>x.CurrencyCode).Distinct().ToListAsync();
        return (await db.Invoices.Where(x=>x.BranchId==b.Id).Select(x=>x.CurrencyCode).Distinct().ToListAsync()).Concat(await db.PaymentReceipts.Where(x=>x.BranchId==b.Id).Select(x=>x.CurrencyCode).Distinct().ToListAsync()).Concat(expenses).Append(b.CurrencyCode).Distinct().Order().ToList();
    }
    internal static async Task<(DailyReportResult Report,List<string> Currencies)> Read(DailyReportQuery q,HttpContext c,SalonDbContext db,bool ownSnapshot=true) {
        var(from,to)=Range(q,c);var b=Branch(c);var currency=Clean(q.Currency).ToUpperInvariant();if(currency.Length==0)currency=b.CurrencyCode;Check(currency.Length==3 && currency.All(char.IsAsciiLetterUpper),"Use a three-letter currency code.");
        Check(ownSnapshot || db.Database.CurrentTransaction!=null,"A shared report snapshot is required.");
        await using var snapshot=ownSnapshot?await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable):null;var asOf=DateTime.UtcNow;
        var currencies=await CurrencyCodes(db,b,asOf);Check(currencies.Contains(currency),"Choose a currency recorded in this branch.");
        var invoiceQuery=db.Invoices.AsNoTracking().Where(x=>x.BranchId==b.Id && x.CurrencyCode==currency && x.IssuedAtUtc!=null && x.IssuedAtUtc<=asOf);
        var receiptQuery=db.PaymentReceipts.AsNoTracking().Where(x=>x.BranchId==b.Id && x.CurrencyCode==currency && x.CreatedAtUtc<=asOf);
        var allocationQuery=db.PaymentAllocations.AsNoTracking().Where(x=>x.BranchId==b.Id && x.Invoice.CurrencyCode==currency && x.PaymentReceipt.CurrencyCode==currency && x.CreatedAtUtc<=asOf);
        Check(await invoiceQuery.CountAsync()<=50000 && await receiptQuery.CountAsync()<=50000 && await allocationQuery.CountAsync()<=100000,"This currency exceeds the interactive report limit. Use a batched reporting pipeline.");
        var invoices=await invoiceQuery.Include(x=>x.Lines).AsSplitQuery().ToListAsync();var receipts=await receiptQuery.ToListAsync();var allocations=await allocationQuery.ToListAsync();var result=DailyReport.Build(from,to,currency,b,asOf,invoices,receipts,allocations);if(snapshot!=null)await snapshot.CommitAsync();return(result,currencies);
    }
    static async Task<IResult> Summary([AsParameters]DailyReportQuery q,HttpContext c,SalonDbContext db) { var(r,currencies)=await Read(q,c,db);return Results.Ok(new {r.From,r.To,r.CurrencyCode,r.TimeZoneId,r.GeneratedAtUtc,r.OpeningPendingPayment,r.OpeningUnusedAdvance,r.Rows,r.Totals,currencies,notes=Notes,unsupported=new[]{"packageAmount","membershipAmount","walletAmount","appointmentAdvance","taxInclusive","cheque","paytm","eWallet","rewardPoints","phonePe","gpay"}}); }
    static async Task<IResult> Details(DateOnly date,string? currency,string? kind,int? page,int? pageSize,HttpContext c,SalonDbContext db) { Choice(kind??"all","all","sales","collections","allocations");var(r,_)=await Read(new(date,date,currency),c,db);var events=r.Events.Where(e=>kind==null || kind=="all" || kind=="sales" && e.Kind.StartsWith("Invoice") || kind=="collections" && e.Kind.StartsWith("Payment ") && e.Kind!="Payment allocated" || kind=="allocations" && (e.Kind.Contains("allocat",StringComparison.OrdinalIgnoreCase) || e.Kind=="Advance applied")).ToList();var(n,s)=Paging(page,pageSize);return Results.Ok(new{date,r.CurrencyCode,r.TimeZoneId,r.GeneratedAtUtc,items=events.Skip((n-1)*s).Take(s),total=events.Count,page=n,pageSize=s}); }
    static readonly (string Label,Func<DailyReportRow,string> Value)[] Columns=[
        ("Service amount",r=>N(r.ServiceAmount)),("Product amount",r=>N(r.ProductAmount)),("Package amount",_=>"Unavailable"),("Membership amount",_=>"Unavailable"),("Wallet amount",_=>"Unavailable"),
        ("Pending amount received",r=>N(r.PendingAmountReceived)),("Appointment advance",_=>"Unavailable"),("Client advance received",r=>N(r.ClientAdvanceReceived)),("Pending payment closing",r=>N(r.PendingPayment)),
        ("Total invoice amount",r=>N(r.TotalInvoiceAmount)),("Discount",r=>N(r.Discount)),("Net sale",r=>N(r.NetSale)),("Exclusive tax",r=>N(r.TaxExclusive)),("Inclusive tax",_=>"Unavailable"),("Grand sale",r=>N(r.GrandSale)),("Total collection",r=>N(r.TotalCollection)),
        ("Cash",r=>N(r.Cash)),("Credit debit card",r=>N(r.Card)),("UPI",r=>N(r.Upi)),("Bank transfer",r=>N(r.BankTransfer)),("Other payment",r=>N(r.Other)),("Cheque",_=>"Unavailable"),("Paytm",_=>"Unavailable"),("E wallet",_=>"Unavailable"),("Reward points",_=>"Unavailable"),("PhonePe",_=>"Unavailable"),("GPay",_=>"Unavailable"),
        ("Bill payments received",r=>N(r.BillPaymentsReceived)),("Advance applied net",r=>N(r.AdvanceApplied)),("Allocations net",r=>N(r.NetAllocated)),("Unused advance closing",r=>N(r.UnusedAdvance)),
        ("Invoices issued",r=>r.InvoiceCount.ToString()),("Invoices voided",r=>r.VoidCount.ToString()),("Receipts received",r=>r.ReceiptCount.ToString()),("Receipts reversed",r=>r.ReversalCount.ToString())
    ];
    static string N(decimal n)=>n.ToString("0.00",CultureInfo.InvariantCulture);
    static async Task<IResult> Export([AsParameters]DailyReportQuery q,string? format,HttpContext c,SalonDbContext db) {
        Choice(format??"xlsx","xlsx","csv","json");var(r,_)=await Read(q,c,db);byte[] bytes;
        if(format=="json")bytes=Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new{schema="salon.daily-report.v1",branch=Branch(c).Name,r.From,r.To,r.CurrencyCode,r.TimeZoneId,r.GeneratedAtUtc,r.OpeningPendingPayment,r.OpeningUnusedAdvance,r.Rows,r.Totals,notes=Notes},JsonSerializerOptions.Web));
        else {var headers=new[]{"Row type","Bill date","Branch","Currency","Time zone","Generated at UTC","Balance rule"}.Concat(Columns.Select(x=>x.Label)).ToArray();var rows=r.Rows.Append(r.Totals).Select(x=>new[]{x.Date==null?"Total":"Day",x.Date?.ToString("yyyy-MM-dd")??"Total",Branch(c).Name,r.CurrencyCode,r.TimeZoneId,r.GeneratedAtUtc.ToString("O"),x.Date==null?"Flow columns summed; closing balances are final-day values":"Net date events; closing balances at day end"}.Concat(Columns.Select(col=>col.Value(x))).ToArray()).ToList();bytes=format=="csv"?Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(StockFiles.Csv(headers,rows))).ToArray():SpreadsheetTables.Write(headers,rows,"Daily report",Columns.Where(x=>x.Value(r.Totals)!="Unavailable").Select(x=>x.Label).ToHashSet());}
        Check(bytes.Length<=5000000,"Export exceeds 5 MB; narrow the dates.");Audit(db,c,"reports.daily-exported");await db.SaveChangesAsync();return Results.File(bytes,format=="json"?"application/json":format=="csv"?"text/csv; charset=utf-8":"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",$"daily-report-{r.From:yyyy-MM-dd}-to-{r.To:yyyy-MM-dd}.{format??"xlsx"}");
    }
}
