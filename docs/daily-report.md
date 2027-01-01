# Daily report

Reports → Daily report is an Owner-only branch report derived from the existing invoice, receipt and allocation records. It adds no financial tables or transaction writes. All UI assets, fonts, icons and exported workbooks are local.

## Dates and navigation

The initial range is today in the selected branch timezone. Filter by inclusive From/To dates, Clear back to today, choose Last 7 days or Refresh the applied report. A range may contain 1–366 days, from 1900 through the branch’s current date. Dates with no events still appear with zero flows and retained closing balances. Today stops at the report generation timestamp; earlier days use local day end.

Each report includes one currency. When billing, receipt or active expense records contain more than one currency, select the recorded currency before applying the filters. A currency used only by expenses has zero billing/payment flows. Amounts from different currencies are never added. The header and exports retain currency, branch, timezone and generation timestamp. Inputs preserve their values after errors. Export always uses the applied dates/currency, even if draft input values have been edited but not filtered.

Click a date or View activity for paged sales, collection and allocation events. Filter this activity to invoices/voids, receipts/reversals or allocations/advance use. Links open the exact local invoice or payment receipt in Billing, including reversed/void documents. Billing now accepts `#/workspace/billing?payment=<receipt ID>` in addition to existing invoice links. Activity amounts belong to the displayed event type; they must not all be summed as cash.

## Calculation rules

Daily values are event-based. An invoice contributes on IssuedAtUtc, not draft creation time. A void subtracts its original amounts on VoidedAtUtc. Drafts, including voided drafts that were never issued, contribute no sales. A later void does not rewrite the original day’s sales.

Service amount and Product amount are the corresponding invoice line subtotals before invoice discount/tax. Total invoice amount is the subtotal; Discount is the invoice-level deduction; Net sale = subtotal − discount; Exclusive tax is the saved invoice tax; Grand sale = net sale + exclusive tax. Voids contribute the inverse values. Product/service prices and tax are read from saved invoice snapshots, not recalculated from current catalogue prices.

Total collection counts each receipt once on receipt creation time. A reversal subtracts it on reversal time. Cash, Card, UPI, Bank transfer and Other use the receipt’s recorded method and reconcile to total collection. Reversing a receipt is a recorded correction; this report does not assert that a bank refund occurred.

Receipt classifications use the original stored payment payload and its direct allocation identity. Bill payments received are direct payments for invoices issued on the receipt’s local day. Pending amount received is direct money collected for invoices issued on earlier days. Client advance received is money originally received as an unallocated advance. Later applying that advance does not change its original collection classification or generate new money. These classifications are included in Total collection and must not be added to it again.

Advance applied (net) records later advance allocations, less their reversals, on their own timestamps. Net allocations includes both direct receipt allocations and later allocations, less reversals. Voiding an invoice releases allocations into unused client credit; it does not remove the original receipt collection. Reversing a receipt releases its allocations and removes its collection on the correction date.

For a local day’s cutoff:

- Pending payment (closing) = cumulative issued invoice totals − cumulative void totals − net allocations through the cutoff.
- Unused advance (closing) = cumulative receipts − cumulative receipt reversals − net allocations through the cutoff.

These are branch balances in the chosen currency, including activity before the selected range. Opening balances show their values before the first selected date. The footer sums flow columns and counts, but takes the final day’s closing balances; it never adds daily closing balances together. No overdue classification or later supplier payments are included in this client billing report.

The report reads invoice, receipt and allocation data in a serializable read transaction and applies one generation cutoff. Money accumulates in decimal minor units and converts once to two-decimal report amounts. The interactive path is capped at 50,000 issued invoices, 50,000 receipts and 100,000 allocations per branch/currency; larger datasets require a batched reporting pipeline. Historical source migration must preserve issue/receipt/allocation/correction timestamps and original receipt linkage before these reports can be reproduced.

## Screenshot fields not yet recorded

Package, membership and wallet sales, appointment-specific advances, inclusive tax and reward redemption are not billed by the current implementation. Payment records do not distinguish Cheque, Paytm, e-wallet, PhonePe or GPay from the established method labels. These reference columns display Unavailable, not invented zero amounts. A checkbox hides them without changing the calculations. UPI is combined; free-text transaction references are never used to guess apps. Generic client advances remain available and separate from appointment-specific advances.

The report currently shows net invoice/receipt counts as separate issued/void and received/reversed counts. This is not a profit, expense, provider commission or statutory tax filing report. Those reports remain separate modules.

## Export and APIs

XLSX, CSV and JSON export the entire applied range, all daily rows, totals and closing-balance rules. Excel monetary/count cells are numeric so spreadsheet calculations work; branch names and other text remain literal, including formula-like values. CSV is formula-safe. JSON is versioned `salon.daily-report.v1` and includes report metadata/notes. Unsupported fields remain explicitly unavailable in tabular exports. Exports are report snapshots, not import files or copies of the full transaction/revision ledger.

| Endpoint | Behavior |
|---|---|
| GET `/api/reports/daily?from=&to=&currency=` | Daily rows, totals, opening/closing balances, currencies and calculation notes |
| GET `/api/reports/daily/details?date=&currency=&kind=&page=&pageSize=` | Paged source events; kind all/sales/collections/allocations |
| GET `/api/reports/daily/export?from=&to=&currency=&format=xlsx` | Matching range export; CSV/JSON also supported |

Owner role, selected branch and assigned-branch authorization apply to every endpoint. Source records from other branches/currencies are excluded. Export writes an audit event; report reads/exports never alter invoices, receipts, allocations, stock, vendor purchases or balances. No schema migration is needed for Daily report.

See [verification](verification.md) for automated and local API evidence. Real source report reconciliation requires the original transaction data; no report or source financial workbook was supplied for this increment.

[Day summary](day-summary.md) is now a second Reports tab using these financial totals, plus completed-appointment client counts and current expense totals. Applied date/currency scope carries between the tabs.

[Billing report](billing-report.md) is an invoice register with service/provider filters and current balances; its selected issue-date cohort differs from this event-day financial report. Shared report currency choices also include draft invoices, allowing zero-flow currencies to stay selectable between tabs.
