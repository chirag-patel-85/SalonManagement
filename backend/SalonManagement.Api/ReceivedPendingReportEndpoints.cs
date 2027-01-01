using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SalonManagement.Infrastructure;
using static SalonManagement.Api.OperationsAccess;
namespace SalonManagement.Api;

internal sealed record ReceivedPendingQuery(DateOnly? From=null,DateOnly? To=null,string? Currency=null,string? Q=null,string Status="Received",string Sort="date",bool Descending=true,int? Page=null,int? PageSize=null);
internal sealed record ReceivedPendingRow(Guid Id,DateOnly Date,DateTime ReceivedAtUtc,Guid InvoiceId,string InvoiceNumber,DateOnly InvoiceDate,Guid ClientId,string ClientName,string ClientPhone,Guid PaymentReceiptId,string ReceiptNumber,string Method,string Reference,string CurrencyCode,decimal Amount,decimal CurrentReceived,string Status,DateTime? ReversedAtUtc,string ReversalReason,bool AllocationReleased,string AllocationReversalReason);
internal sealed record ReceivedPendingData(DateOnly? From,DateOnly? To,string CurrencyCode,string TimeZoneId,DateTime GeneratedAtUtc,List<string> Currencies,List<ReceivedPendingRow> Rows);
internal static class ReceivedPendingReportEndpoints
{
    internal static readonly string[] Notes=[
        "Received pending payments are original direct receipts against invoices issued on an earlier branch-local calendar day, matching Daily report's classification. Same-day bill payments, unallocated advances and later applications of existing advances are excluded. Each row is the original allocation to one invoice, not the receipt's full face amount.",
        "Dates filter receipt collection dates, not invoice issue dates or later allocation dates. All history is the default; optional date ranges support up to 366 inclusive days through today. Client/contact and invoice/receipt labels use saved financial snapshots and exact document IDs.",
        "Received is the default status. Reversed receipts can be reviewed with All or Reversed. Amount retains the original collection; Current received is zero after receipt reversal. Totals cover all matching pages in one currency. They describe current receipt status, not Daily report's net event-day collection: a later reversal may restate an earlier collection cohort here.",
        "Voiding an invoice releases its allocation to advance credit without reversing the receipt or collecting money again. Such a payment remains Received and is marked Allocation released. Applying that credit elsewhere does not create another received-pending row.",
        "Review/reverse receipt opens Billing's existing correction flow. Receipt reversal requires an Owner, a reason and current version; it reverses the whole receipt and all active allocations, can reopen other invoice dues, and sends no refund. No payment records are physically deleted from this report.",
        "Recorded methods are Cash/Card/UPI/BankTransfer/Other. Payment apps are not inferred from references. Missing original-invoice evidence is not reconstructed from a matching client, phone or allocation. Exports are report snapshots, not transaction migration files."
    ];
    internal static void Map(RouteGroupBuilder r){r.MapGet("/received-pending",List);r.MapGet("/received-pending/export",Export);}
    static async Task<ReceivedPendingData> Read(ReceivedPendingQuery q,HttpContext c,SalonDbContext db)
    {
        var branch=Branch(c);DateOnly? from=null,to=null;
        if(q.From!=null || q.To!=null){var range=ReportEndpoints.Range(new(q.From,q.To),c);from=range.From;to=range.To;}
        Choice(q.Status,"Received","Reversed","All");Choice(q.Sort,"date","invoice","client","contact","amount","method");Check(q.Q==null || q.Q.Length<=200,"Search at most 200 characters.");
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var now=DateTime.UtcNow;var currency=Clean(q.Currency).ToUpperInvariant();if(currency.Length==0)currency=branch.CurrencyCode;
        Check(currency.Length==3 && currency.All(char.IsAsciiLetterUpper),"Use a three-letter currency code.");var currencies=await ReportEndpoints.CurrencyCodes(db,branch,now);Check(currencies.Contains(currency),"Choose a currency recorded in this branch.");
        var query=db.PaymentAllocations.AsNoTracking().Where(a=>a.BranchId==branch.Id && a.Invoice.BranchId==branch.Id && a.PaymentReceipt.BranchId==branch.Id && a.PaymentReceipt.CurrencyCode==currency && a.Invoice.CurrencyCode==currency && a.CreatedAtUtc<=now && a.PaymentReceipt.CreatedAtUtc<=now && a.Invoice.IssuedAtUtc!=null && a.Invoice.IssuedAtUtc<=now && a.RequestId==a.PaymentReceipt.RequestId);
        Check(await query.CountAsync()<=100000,"This currency exceeds the interactive received-payment report limit.");
        var allocations=await query.Include(a=>a.Invoice).Include(a=>a.PaymentReceipt).ToListAsync();
        var zone=TimeZoneInfo.FindSystemTimeZoneById(branch.TimeZoneId);DateOnly Day(DateTime at)=>DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(at,DateTimeKind.Utc),zone));
        var rows=new List<ReceivedPendingRow>();
        foreach(var a in allocations){var p=a.PaymentReceipt;var i=a.Invoice;var day=Day(p.CreatedAtUtc);if(DailyReport.OriginalInvoice(p)!=i.Id || Day(i.IssuedAtUtc!.Value)>=day || (from!=null && day<from) || (to!=null && day>to))continue;
            var reversed=p.ReversedAtUtc!=null && p.ReversedAtUtc<=now;var status=reversed?"Reversed":"Received";if(q.Status!="All" && q.Status!=status)continue;
            var row=new ReceivedPendingRow(a.Id,day,DateTime.SpecifyKind(p.CreatedAtUtc,DateTimeKind.Utc),i.Id,i.Number,Day(i.IssuedAtUtc.Value),i.ClientId,i.ClientName,i.ClientPhone,p.Id,p.Number,p.Method,p.Reference,currency,a.AmountMinor/100m,reversed?0:a.AmountMinor/100m,status,reversed?DateTime.SpecifyKind(p.ReversedAtUtc!.Value,DateTimeKind.Utc):null,reversed?p.ReversalReason:"",a.ReversedAtUtc!=null && a.ReversedAtUtc<=now,a.ReversalReason);
            if(!string.IsNullOrWhiteSpace(q.Q) && !string.Join(' ',row.InvoiceNumber,row.ClientName,row.ClientPhone,row.ReceiptNumber,row.Method,row.Reference,row.Status,N(row.Amount),row.ReversalReason,row.AllocationReversalReason).Contains(q.Q.Trim(),StringComparison.OrdinalIgnoreCase))continue;rows.Add(row);
        }
        Func<ReceivedPendingRow,object> key=q.Sort switch{"date"=>x=>x.ReceivedAtUtc,"invoice"=>x=>x.InvoiceNumber,"client"=>x=>x.ClientName,"contact"=>x=>x.ClientPhone,"amount"=>x=>x.Amount,_=>x=>x.Method};rows=(q.Descending?rows.OrderByDescending(key):rows.OrderBy(key)).ThenBy(x=>x.Id).ToList();await tx.CommitAsync();return new(from,to,currency,branch.TimeZoneId,DateTime.SpecifyKind(now,DateTimeKind.Utc),currencies,rows);
    }
    static object Totals(List<ReceivedPendingRow> rows)=>new{amount=rows.Sum(x=>x.Amount),received=rows.Sum(x=>x.CurrentReceived),reversed=rows.Where(x=>x.Status=="Reversed").Sum(x=>x.Amount),count=rows.Count};
    static string N(decimal x)=>x.ToString("0.00",CultureInfo.InvariantCulture);
    static async Task<IResult> List([AsParameters]ReceivedPendingQuery q,HttpContext c,SalonDbContext db){var r=await Read(q,c,db);var(n,s)=Paging(q.Page,q.PageSize);return Results.Ok(new{r.From,r.To,r.CurrencyCode,r.TimeZoneId,r.GeneratedAtUtc,currencies=r.Currencies,items=r.Rows.Skip((n-1)*s).Take(s),total=r.Rows.Count,page=n,pageSize=s,totals=Totals(r.Rows),notes=Notes});}
    static async Task<IResult> Export([AsParameters]ReceivedPendingQuery q,string? format,HttpContext c,SalonDbContext db)
    {
        Choice(format??"xlsx","xlsx","csv","json");var r=await Read(q,c,db);Check(r.Rows.Count<=5000,"Export at most 5,000 matching payments; narrow the filters.");byte[] bytes;
        if(format=="json")bytes=Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new{schema="salon.received-pending.v1",branch=Branch(c).Name,r.From,r.To,r.CurrencyCode,r.TimeZoneId,r.GeneratedAtUtc,rows=r.Rows,totals=Totals(r.Rows),notes=Notes},JsonSerializerOptions.Web));
        else {var headers=new[]{"Date","Invoice ID","Client name","Contact number","Amount","Payment method","Status","Current received","Receipt number","Reference","Invoice record ID","Receipt ID","Allocation ID","Client ID","Invoice date","Reversed at UTC","Reversal reason","Allocation released","Allocation release reason","Currency","Branch","From date","To date","Time zone","Generated at UTC"};var rows=r.Rows.Select(x=>new[]{x.Date.ToString("yyyy-MM-dd"),x.InvoiceNumber,x.ClientName,x.ClientPhone,N(x.Amount),x.Method,x.Status,N(x.CurrentReceived),x.ReceiptNumber,x.Reference,x.InvoiceId.ToString(),x.PaymentReceiptId.ToString(),x.Id.ToString(),x.ClientId.ToString(),x.InvoiceDate.ToString("yyyy-MM-dd"),x.ReversedAtUtc?.ToString("O")??"",x.ReversalReason,x.AllocationReleased?"Yes":"No",x.AllocationReversalReason,r.CurrencyCode,Branch(c).Name,r.From?.ToString("yyyy-MM-dd")??"All history",r.To?.ToString("yyyy-MM-dd")??"Through generation time",r.TimeZoneId,r.GeneratedAtUtc.ToString("O")}).ToList();bytes=format=="csv"?Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(StockFiles.Csv(headers,rows))).ToArray():SpreadsheetTables.Write(headers,rows,"Received pending payments",new HashSet<string>{"Amount","Current received"});}
        Check(bytes.Length<=5000000,"Export exceeds 5 MB; narrow the filters.");Audit(db,c,"reports.received-pending-exported");await db.SaveChangesAsync();return Results.File(bytes,format=="json"?"application/json":format=="csv"?"text/csv; charset=utf-8":"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",$"received-pending-payments-{r.From?.ToString("yyyy-MM-dd")??"all-history"}.{format??"xlsx"}");
    }
}
