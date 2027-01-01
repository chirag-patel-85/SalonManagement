using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;
namespace SalonManagement.Api;

internal sealed record DaySummaryRow(string Key,string Label,decimal? Value,string Kind,string Definition);
internal sealed record DaySummaryQuery(DateOnly? From=null,DateOnly? To=null,string? Currency=null,string? Q=null,string? Sort=null,bool Descending=false,int? Page=null,int? PageSize=null);
internal sealed record DaySummaryResult(DailyReportResult Daily,List<string> Currencies,List<DaySummaryRow> Rows);
internal static class DaySummaryEndpoints
{
    internal static readonly string[] Notes=[
        "Financial totals reuse Daily report: flows cover the selected dates, and pending payable by clients is the final-date closing balance including prior activity. Rows overlap and include counts; never sum all summary rows into a grand total.",
        "Today's Clients means distinct clients with currently completed appointments whose saved start date falls in the selected branch-local range. Today's new clients means their first known completed appointment starts in that range. Counts span the branch, independent of invoice currency; multiple visits count once. Imported client summary dates and profiles without a completed appointment do not manufacture visits.",
        "Expenses Today uses current active expense records by SpentOn in the selected range/currency. Later expense edits restate this register total; no historical expense correction ledger is inferred.",
        "Online payment is UPI plus BankTransfer only, excluding cards and Other. Other-method receipts remain included in Total Collection; see Daily report for that breakdown. Separate Paytm/GPay/PhonePe, cheque, wallet, rewards, appointment advance and earned commission amounts are unavailable. Commission configuration is not an earned commission ledger.",
        "Total invoice amount is pre-discount subtotal; Total TAX displays the recorded exclusive tax with inclusive tax unavailable. Generic client advances and additional payment-method details remain available in Daily report. Exports include every matching metric across pages, with value kind and definitions."
    ];
    internal static void Map(RouteGroupBuilder r) { r.MapGet("/day-summary",List);r.MapGet("/day-summary/export",Export); }
    static async Task<DaySummaryResult> Read(DaySummaryQuery q,HttpContext c,SalonDbContext db) {
        await using var snapshot=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var(d,currencies)=await ReportEndpoints.Read(new(q.From,q.To,q.Currency),c,db,false);var b=Branch(c);var zone=TimeZoneInfo.FindSystemTimeZoneById(b.TimeZoneId);
        DateOnly Day(DateTime at)=>DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(at,DateTimeKind.Utc),zone));
        var visitsQuery=db.Appointments.AsNoTracking().Where(x=>x.BranchId==b.Id && x.Status=="Completed" && x.StartsAtUtc<=d.GeneratedAtUtc);
        Check(await visitsQuery.CountAsync()<=100000,"This branch exceeds the interactive completed-visit report limit.");
        var visits=await visitsQuery.Select(x=>new{x.ClientId,x.StartsAtUtc}).ToListAsync();var firstVisits=visits.GroupBy(x=>x.ClientId).Select(g=>Day(g.Min(x=>x.StartsAtUtc))).ToList();
        var clients=visits.Where(x=>Day(x.StartsAtUtc)>=d.From && Day(x.StartsAtUtc)<=d.To).Select(x=>x.ClientId).Distinct().Count();var newClients=firstVisits.Count(day=>day>=d.From && day<=d.To);
        var expenseQuery=db.Expenses.AsNoTracking().Where(x=>x.BranchId==b.Id && x.IsActive && x.CurrencyCode==d.CurrencyCode && x.SpentOn>=d.From && x.SpentOn<=d.To && x.CreatedAtUtc<=d.GeneratedAtUtc);
        Check(await expenseQuery.CountAsync()<=50000,"This range exceeds the interactive expense report limit.");var expenses=(await expenseQuery.Select(x=>x.AmountMinor).ToListAsync()).Sum(x=>(decimal)x)/100m;
        var t=d.Totals;DaySummaryRow Money(string key,string label,decimal amount,string definition)=>new(key,label,amount,"Money",definition);DaySummaryRow Unavailable(string key,string label,string definition)=>new(key,label,null,"Unavailable",definition);
        var rows=new List<DaySummaryRow>{
            Money("totalInvoiceAmount","Total invoice amount",t.TotalInvoiceAmount,"Issued invoice subtotal less void subtotals on their event dates, before discount/tax."),
            Money("pendingPayable","Pending payable by clients",t.PendingPayment,"Closing pending payment at the final selected date; includes invoices and allocations before this range."),
            Money("totalCollection","Total Collection",t.TotalCollection,"Receipts less recorded reversals in the selected range; advances count only when money was received."),
            Money("productSales","Product Sales",t.ProductAmount,"Product line subtotals less voids, before invoice-level discount/tax."),
            Money("serviceSales","Service Sales",t.ServiceAmount,"Service line subtotals less voids, before invoice-level discount/tax."),
            Money("pendingReceived","Pending payment received",t.PendingAmountReceived,"Direct receipts for invoices issued on earlier local days, net of receipt reversals."),
            Unavailable("appointmentAdvance","Appointment advance","No appointment-specific advance linkage is recorded. Generic client advances are reported in Daily report."),
            Unavailable("walletRecharged","Wallet re-charged","Wallet recharge ledger is not implemented."),
            Money("cash","Cash",t.Cash,"Receipts recorded as Cash less their reversals."),
            Money("onlinePayment","Online payment",t.Upi+t.BankTransfer,"UPI plus BankTransfer receipts, net of reversals; excludes Card and Other."),
            Money("card","Credit/Debit Card",t.Card,"Receipts recorded as Card less their reversals."),
            Unavailable("cheque","Cheque","Cheque is not a distinct recorded receipt method."),
            Unavailable("walletPaid","Paid by wallet","Wallet redemption ledger is not implemented."),
            Unavailable("paytm","Paytm","UPI receipts do not record a separate payment-app category."),
            Unavailable("gpay","Gpay","UPI receipts do not record a separate payment-app category."),
            Unavailable("phonePe","PhonePe","UPI receipts do not record a separate payment-app category."),
            Unavailable("rewardsPaid","Paid by Reward points","Reward redemption ledger is not implemented."),
            Money("discount","Total Discount given",t.Discount,"Saved invoice discounts less discounts on voids, using event dates."),
            new("tax","Total TAX",t.TaxExclusive,"Tax","Exclusive tax is recorded; inclusive tax is unavailable in current billing."),
            Unavailable("commissions","Total commissions payable","Stored commission rates are configuration; no earned commission/payable ledger exists."),
            new("clients","Today's Clients",clients,"Count","Distinct clients with completed appointments starting in the selected branch-local range; independent of currency."),
            new("newClients","Today's new clients",newClients,"Count","Distinct clients whose first known completed appointment starts in the selected branch-local range."),
            Money("expenses","Expenses Today",expenses,"Current active expense register total by SpentOn and selected currency; edits may restate earlier dates.")
        };
        if(!string.IsNullOrWhiteSpace(q.Q)){Check(q.Q.Length<=200,"Search at most 200 characters.");var term=q.Q.Trim();rows=rows.Where(x=>string.Join(' ',x.Label,x.Definition,x.Kind,x.Value?.ToString(x.Kind=="Count"?"0":"0.00",CultureInfo.InvariantCulture)??"Unavailable").Contains(term,StringComparison.OrdinalIgnoreCase)).ToList();}
        if(q.Sort!=null){Choice(q.Sort,"label","value");if(q.Sort=="label")rows=(q.Descending?rows.OrderByDescending(x=>x.Label,StringComparer.OrdinalIgnoreCase):rows.OrderBy(x=>x.Label,StringComparer.OrdinalIgnoreCase)).ThenBy(x=>x.Key).ToList();else rows=rows.OrderBy(x=>x.Value==null).ThenBy(x=>q.Descending?-x.Value:x.Value).ThenBy(x=>x.Label,StringComparer.OrdinalIgnoreCase).ToList();}
        await snapshot.CommitAsync();return new(d,currencies,rows);
    }
    static async Task<IResult> List([AsParameters]DaySummaryQuery q,HttpContext c,SalonDbContext db) { var r=await Read(q,c,db);var(page,size)=Paging(q.Page,q.PageSize);return Results.Ok(new{r.Daily.From,r.Daily.To,r.Daily.CurrencyCode,r.Daily.TimeZoneId,r.Daily.GeneratedAtUtc,currencies=r.Currencies,items=r.Rows.Skip((page-1)*size).Take(size),total=r.Rows.Count,page,pageSize=size,notes=ReportEndpoints.Notes.Concat(Notes),clientCountBasis="Completed appointments by saved start date; first completed visit defines new clients."}); }
    static async Task<IResult> Export([AsParameters]DaySummaryQuery q,string? format,HttpContext c,SalonDbContext db) {
        Choice(format??"xlsx","xlsx","csv","json");var r=await Read(q,c,db);var d=r.Daily;byte[] bytes;
        if(format=="json")bytes=Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new{schema="salon.day-summary.v1",branch=Branch(c).Name,d.From,d.To,d.CurrencyCode,d.TimeZoneId,d.GeneratedAtUtc,rows=r.Rows,notes=ReportEndpoints.Notes.Concat(Notes)},JsonSerializerOptions.Web));
        else {string N(decimal? value,string kind="Money")=>value?.ToString(kind=="Count"?"0":"0.00",CultureInfo.InvariantCulture)??"";var headers=new[]{"Sales type","Value","Value kind","Status","Inclusive tax","Exclusive tax","Definition","From date","To date","Branch","Currency","Time zone","Generated at UTC"};var rows=r.Rows.Select(x=>new[]{x.Label,N(x.Value,x.Kind),x.Kind,x.Kind=="Unavailable"?"Unavailable":x.Kind=="Tax"?"Exclusive recorded; inclusive unavailable":"Recorded", "",x.Kind=="Tax"?N(x.Value):"",x.Definition,d.From.ToString("yyyy-MM-dd"),d.To.ToString("yyyy-MM-dd"),Branch(c).Name,x.Kind=="Count"?"Not applicable":d.CurrencyCode,d.TimeZoneId,d.GeneratedAtUtc.ToString("O")}).ToList();bytes=format=="csv"?Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(StockFiles.Csv(headers,rows))).ToArray():SpreadsheetTables.Write(headers,rows,"Day summary",new HashSet<string>{"Value","Inclusive tax","Exclusive tax"});}
        Check(bytes.Length<=5000000,"Export exceeds 5 MB; narrow the filters.");Audit(db,c,"reports.day-summary-exported");await db.SaveChangesAsync();return Results.File(bytes,format=="json"?"application/json":format=="csv"?"text/csv; charset=utf-8":"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",$"day-summary-{d.From:yyyy-MM-dd}-to-{d.To:yyyy-MM-dd}.{format??"xlsx"}");
    }
}
