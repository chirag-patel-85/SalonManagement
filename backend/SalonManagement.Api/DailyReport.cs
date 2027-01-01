using System.Text.Json;
using SalonManagement.Domain;
namespace SalonManagement.Api;

// Amounts are decimal minor units while accumulating; convert once at the API boundary.
internal sealed class DailyAmounts
{
    public decimal Service, Product, Subtotal, Discount, Tax, Sales, Collection, Cash, Card, Upi, BankTransfer, Other;
    public decimal BillPayments, PendingReceived, AdvanceReceived, AdvanceApplied, Allocated;
    public int Invoices, Voids, Receipts, Reversals;
    public void Add(DailyAmounts x) { Service+=x.Service;Product+=x.Product;Subtotal+=x.Subtotal;Discount+=x.Discount;Tax+=x.Tax;Sales+=x.Sales;Collection+=x.Collection;Cash+=x.Cash;Card+=x.Card;Upi+=x.Upi;BankTransfer+=x.BankTransfer;Other+=x.Other;BillPayments+=x.BillPayments;PendingReceived+=x.PendingReceived;AdvanceReceived+=x.AdvanceReceived;AdvanceApplied+=x.AdvanceApplied;Allocated+=x.Allocated;Invoices+=x.Invoices;Voids+=x.Voids;Receipts+=x.Receipts;Reversals+=x.Reversals; }
    public DailyReportRow Row(DateOnly? date,decimal pending,decimal advance) => new(date,Invoices,Voids,Receipts,Reversals,Service/100m,Product/100m,Subtotal/100m,Discount/100m,(Subtotal-Discount)/100m,Tax/100m,Sales/100m,Collection/100m,BillPayments/100m,PendingReceived/100m,AdvanceReceived/100m,AdvanceApplied/100m,Allocated/100m,pending/100m,advance/100m,Cash/100m,Card/100m,Upi/100m,BankTransfer/100m,Other/100m);
}
internal sealed record DailyReportRow(DateOnly? Date,int InvoiceCount,int VoidCount,int ReceiptCount,int ReversalCount,
    decimal ServiceAmount,decimal ProductAmount,decimal TotalInvoiceAmount,decimal Discount,decimal NetSale,decimal TaxExclusive,decimal GrandSale,decimal TotalCollection,
    decimal BillPaymentsReceived,decimal PendingAmountReceived,decimal ClientAdvanceReceived,decimal AdvanceApplied,decimal NetAllocated,decimal PendingPayment,decimal UnusedAdvance,
    decimal Cash,decimal Card,decimal Upi,decimal BankTransfer,decimal Other);
internal sealed record DailyReportEvent(string Id,string Kind,DateOnly Date,DateTime OccurredAtUtc,Guid? InvoiceId,Guid? PaymentReceiptId,string Number,string ClientName,decimal Amount,string Method,string Reason);
internal sealed record DailyReportResult(DateOnly From,DateOnly To,string CurrencyCode,string TimeZoneId,DateTime GeneratedAtUtc,decimal OpeningPendingPayment,decimal OpeningUnusedAdvance,List<DailyReportRow> Rows,DailyReportRow Totals,List<DailyReportEvent> Events);
internal static class DailyReport
{
    internal static Guid? OriginalInvoice(PaymentReceipt p) { try { using var json=JsonDocument.Parse(p.CreatePayload); if((json.RootElement.TryGetProperty("InvoiceId",out var id) || json.RootElement.TryGetProperty("invoiceId",out id)) && id.ValueKind==JsonValueKind.String && Guid.TryParse(id.GetString(),out var value))return value; } catch(JsonException) { } return null; }
    public static DailyReportResult Build(DateOnly from,DateOnly to,string currency,Branch branch,DateTime asOf,List<Invoice> invoices,List<PaymentReceipt> receipts,List<PaymentAllocation> allocations)
    {
        var zone=TimeZoneInfo.FindSystemTimeZoneById(branch.TimeZoneId);
        DateOnly Day(DateTime at)=>DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(at,DateTimeKind.Utc),zone));
        var ledger=new SortedDictionary<DateOnly,DailyAmounts>();var events=new List<DailyReportEvent>();
        DailyAmounts? At(DateTime at) { if(at>asOf)return null;var day=Day(at);if(day>to)return null;if(!ledger.TryGetValue(day,out var a)){a=new();ledger.Add(day,a);}return a; }
        void Event(string id,string kind,DateTime at,Guid? invoiceId,Guid? receiptId,string number,string client,decimal minor,string method="",string reason="") { var day=Day(at);if(at<=asOf && day>=from && day<=to)events.Add(new(id,kind,day,DateTime.SpecifyKind(at,DateTimeKind.Utc),invoiceId,receiptId,number,client,minor/100m,method,reason)); }
        var invoiceMap=invoices.ToDictionary(x=>x.Id);var receiptMap=receipts.ToDictionary(x=>x.Id);
        foreach(var i in invoices.Where(x=>x.IssuedAtUtc!=null)) {
            void Sale(DateTime at,int sign) { var a=At(at);if(a==null)return; a.Service+=sign*i.Lines.Where(l=>l.ServiceId!=null).Sum(l=>(decimal)l.TotalMinor);a.Product+=sign*i.Lines.Where(l=>l.ProductId!=null).Sum(l=>(decimal)l.TotalMinor);a.Subtotal+=sign*(decimal)i.SubtotalMinor;a.Discount+=sign*(decimal)i.DiscountMinor;a.Tax+=sign*(decimal)i.TaxMinor;a.Sales+=sign*(decimal)i.TotalMinor;if(sign>0)a.Invoices++;else a.Voids++;Event(i.Id+":"+(sign>0?"issue":"void"),sign>0?"Invoice issued":"Invoice voided",at,i.Id,null,i.Number,i.ClientName,sign*(decimal)i.TotalMinor,reason:sign>0?"":i.VoidReason); }
            Sale(i.IssuedAtUtc!.Value,1);if(i.VoidedAtUtc!=null)Sale(i.VoidedAtUtc.Value,-1);
        }
        var origins=receipts.ToDictionary(x=>x.Id,OriginalInvoice);
        var direct=allocations.Where(x=>receiptMap.TryGetValue(x.PaymentReceiptId,out var p) && x.RequestId==p.RequestId && origins[p.Id]==x.InvoiceId).GroupBy(x=>x.PaymentReceiptId).ToDictionary(g=>g.Key,g=>g.ToList());
        foreach(var p in receipts) {
            var original=direct.GetValueOrDefault(p.Id)??[];var bill=original.Where(x=>invoiceMap.TryGetValue(x.InvoiceId,out var i) && i.IssuedAtUtc!=null && Day(i.IssuedAtUtc.Value)==Day(p.CreatedAtUtc)).Sum(x=>(decimal)x.AmountMinor);
            var pending=original.Where(x=>invoiceMap.TryGetValue(x.InvoiceId,out var i) && i.IssuedAtUtc!=null && Day(i.IssuedAtUtc.Value)<Day(p.CreatedAtUtc)).Sum(x=>(decimal)x.AmountMinor);
            var advance=p.AmountMinor-original.Sum(x=>(decimal)x.AmountMinor);
            void Collection(DateTime at,int sign) { var a=At(at);if(a==null)return;var amount=sign*(decimal)p.AmountMinor;a.Collection+=amount;a.BillPayments+=sign*bill;a.PendingReceived+=sign*pending;a.AdvanceReceived+=sign*advance;if(sign>0)a.Receipts++;else a.Reversals++;
                switch(p.Method){case "Cash":a.Cash+=amount;break;case "Card":a.Card+=amount;break;case "UPI":a.Upi+=amount;break;case "BankTransfer":a.BankTransfer+=amount;break;default:a.Other+=amount;break;}
                Event(p.Id+":"+(sign>0?"receive":"reverse"),sign>0?"Payment received":"Payment reversed",at,null,p.Id,p.Number,p.ClientName,amount,p.Method,sign>0?p.Reference:p.ReversalReason); }
            Collection(p.CreatedAtUtc,1);if(p.ReversedAtUtc!=null)Collection(p.ReversedAtUtc.Value,-1);
        }
        foreach(var allocation in allocations) {
            if(!invoiceMap.TryGetValue(allocation.InvoiceId,out var i) || i.IssuedAtUtc==null || !receiptMap.TryGetValue(allocation.PaymentReceiptId,out var p))continue;
            var advance=allocation.RequestId!=p.RequestId || origins[p.Id]!=allocation.InvoiceId;
            void Allocate(DateTime at,int sign) { var a=At(at);if(a==null)return;a.Allocated+=sign*(decimal)allocation.AmountMinor;if(advance)a.AdvanceApplied+=sign*(decimal)allocation.AmountMinor;
                Event(allocation.Id+":"+(sign>0?"apply":"release"),sign>0?(advance?"Advance applied":"Payment allocated"):"Allocation reversed",at,i.Id,p.Id,p.Number+" → "+i.Number,i.ClientName,sign*(decimal)allocation.AmountMinor,reason:sign>0?"":allocation.ReversalReason); }
            Allocate(allocation.CreatedAtUtc,1);if(allocation.ReversedAtUtc!=null)Allocate(allocation.ReversedAtUtc.Value,-1);
        }
        var running=new DailyAmounts();foreach(var prior in ledger.Where(x=>x.Key<from))running.Add(prior.Value);var openingPending=running.Sales-running.Allocated;var openingAdvance=running.Collection-running.Allocated;var period=new DailyAmounts();var rows=new List<DailyReportRow>();
        for(var date=from;date<=to;date=date.AddDays(1)){var a=ledger.GetValueOrDefault(date)??new();running.Add(a);period.Add(a);rows.Add(a.Row(date,running.Sales-running.Allocated,running.Collection-running.Allocated));}
        return new(from,to,currency,branch.TimeZoneId,DateTime.SpecifyKind(asOf,DateTimeKind.Utc),openingPending/100m,openingAdvance/100m,rows,period.Row(null,running.Sales-running.Allocated,running.Collection-running.Allocated),events.OrderByDescending(x=>x.OccurredAtUtc).ThenBy(x=>x.Id,StringComparer.Ordinal).ToList());
    }
}
