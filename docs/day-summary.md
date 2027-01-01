# Day summary

Reports → Day summary presents the screenshot’s 23 Sales Type / Amount rows for one date or an inclusive date range. It shares the Daily report billing calculations and adds completed-appointment client counts and the expense register total. All assets are local; the report is Owner-only and branch-scoped.

## Filters and table

Initial dates are today in the selected branch timezone. Filter, Clear, Last 7 days and Refresh are available. Select a recorded branch currency; currencies used only by active expenses are also available consistently in both report tabs. Money stays in one currency. Dates support up to 366 inclusive days, from 1900 through today. Today is partial through the generation timestamp.

Search sales types, values or their visible definitions. Sort Sales Type alphabetically or Amount numerically; unavailable amounts remain last. Numeric sort is only ordering: client counts and money have different units. Pagination supports 10/25/50 rows. Both report tabs preserve the applied date/currency scope when switching. Draft inputs are retained on failure; export uses the applied scope and current search/sort, across all matching pages.

The two-column table distinguishes currency amounts, integer client counts, unavailable values and the exclusive/inclusive tax breakdown. There is no grand total across rows because many metrics overlap and counts are not money.

## Screenshot rows and definitions

| Sales type | Source / calculation |
|---|---|
| Total invoice amount | Saved invoice subtotals, less void subtotals on their event dates; before discount/tax. |
| Pending payable by clients | Final selected date’s closing receivable, including invoices/allocations before the range. It is never a sum of daily closing balances. |
| Total Collection | Receipts less receipt reversals in the range; advance allocations do not create a new collection. |
| Product Sales / Service Sales | Matching saved line subtotals less voids, before invoice-level discount/tax. |
| Pending payment received | Direct receipts for invoices issued on earlier local days, net of receipt reversals. |
| Appointment advance / Wallet re-charged | Unavailable; there is no appointment-specific advance or wallet recharge ledger. Generic client advances remain in Daily report. |
| Cash | Cash receipts less their reversals. |
| Online payment | UPI plus BankTransfer receipts less reversals. Card and Other are excluded. Other-method money is still included in Total Collection; see Daily report for that breakdown. |
| Credit/Debit Card | Card receipts less their reversals. |
| Cheque / Paid by wallet / Paytm / Gpay / PhonePe / Paid by Reward points | Unavailable because current billing has no separate category or redemption ledger. App names are not inferred from free-text references. |
| Total Discount given | Saved invoice discounts less discounts on voided invoices, on their event dates. |
| Total TAX | Recorded exclusive tax; inclusive tax explicitly unavailable. Export retains value kind and both tax component columns. |
| Total commissions payable | Unavailable. Stored commission rules do not establish earned commission or a payable ledger. |
| Today's Clients | Distinct clients with currently completed appointments whose saved start date falls in the selected branch-local range. |
| Today's new clients | Distinct clients whose first known completed appointment starts in that range. |
| Expenses Today | Current active expense register total by SpentOn and selected currency. |

## Client-count choice

The user selected completed appointments, with new meaning first completed visit. Counts do not depend on bills, invoice currency, profile creation dates or imported client summary dates. Multiple appointments across one or several selected days count once per client. First visit is checked against all known completed appointments in this branch, including dates before the selected range. Cancelled, pending and other non-completed statuses do not qualify.

The appointment model has a saved start timestamp and current status, not a historical completion-time/status ledger. Counts therefore use the start date and current Completed status; later status corrections may restate the count. Archived client profiles do not erase their completed appointments. Imported client first/last-visit snapshots do not manufacture visits. Migrate/reconcile the actual historical appointments before relying on historical new-client counts; incomplete appointment history can make first known visits differ from real first visits.

Client counts are branch-wide and independent of financial currency. A range’s count is unique clients for the whole range, not a sum of daily unique counts.

## Snapshot and expenses

Financial rows use Daily report’s existing issue, collection, allocation, void and reversal rules. Invoice and payment corrections affect their event dates. Pending payable is the closing balance at the selected end date, capped at generation time for today. See [Daily report](daily-report.md).

Completed visits, expenses and financial data are read inside one serializable report transaction with a shared generation cutoff. Expenses use the current active register values by SpentOn; later edits restate past expense totals because there is no immutable expense correction ledger. Expenses are separate from collections and are not silently deducted from receipt-method totals. This report does not calculate profit or a cash-drawer closing balance.

Interactive limits remain 50,000 issued invoices, 50,000 receipts and 100,000 allocations per currency, plus 100,000 completed appointments per branch and 50,000 matching expenses. Larger data requires a batched reporting pipeline. No new tables or database migration are introduced.

## Export and API

XLSX, CSV and versioned JSON (`salon.day-summary.v1`) include every matching row across pages, applied dates/currency, branch/timezone, generation timestamp and definitions. Excel values/counts are numeric; unavailable values are blank with explicit status. Tax exports retain recorded exclusive and unavailable inclusive components. Counts are labelled Count with currency Not applicable. Literal text and formula-safe CSV follow the existing spreadsheet helpers. These are report exports, not transaction import files.

| Endpoint | Behavior |
|---|---|
| GET `/api/reports/day-summary?from=&to=&currency=&q=&sort=&descending=&page=&pageSize=` | Filtered and paged 23-metric summary; sort label/value |
| GET `/api/reports/day-summary/export?from=&to=&currency=&q=&sort=&descending=&format=xlsx` | Full matching export; CSV/JSON also supported |

Every endpoint requires Owner and an authorized selected branch. Reads/exports do not alter invoices, receipts, allocations, appointments, clients, expenses, purchases or stock; export writes an audit event. No populated source summary workbook was supplied. See [verification](verification.md) for checks and current visual-test limitations.
