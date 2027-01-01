# Received pending payments report

Reports → Received pending payments implements the screenshot's collection register with search, sorting, page size/pagination and XLSX/CSV/JSON export. It links actual invoice/receipt IDs to Billing and uses only local UI assets. The initial view is all collection history in the branch currency, with Received status; optional date/currency/status filters are available.

## What qualifies

Each row is an original direct receipt allocation against an invoice issued on an earlier **branch-local calendar day**. The same original-invoice payload and request-ID evidence used by Daily report classifies direct collections. Reusing its parser prevents the two reports from guessing different origins. Same-day payments, unallocated advances and later applications of existing advance credit are excluded. Missing original evidence is not inferred from client/contact or allocation similarity.

Collection date is receipt CreatedAtUtc converted to the selected branch timezone, not invoice issue or later allocation date. Amount is the original allocated amount, never a shared receipt's face amount. Client name/contact and document numbers are financial snapshots. IDs remain exact, including archived clients and corrected documents. Current provider/client names are not substituted.

Date range filters support 1–366 inclusive days through branch today; all-history mode has no date restriction other than report generation time. Search matches invoice/receipt numbers, saved client/contact, method/reference, original amount, status and correction reasons. Sort by collection date, invoice, client, contact, amount or method. All-match totals remain independent of pagination. Currency is explicit; currencies are never added together.

## Reversals and released allocations

Default Received excludes reversed receipts. All and Reversed expose original amounts, reversal dates/reasons and zero Current received for reversed rows. Footer original amount, current received and reversed amount cover all matching rows/pages, including the status/search filters. This is a current-status receipt cohort: a later receipt reversal can restate the selected historical collection cohort. Daily report instead records a negative event on the reversal date, so its date-filtered net can differ.

Invoice voiding releases allocations into client credit but does not reverse collection or refund money. These rows stay Received and display Allocation released to credit. Reapplying that credit creates no additional received-pending collection. A reversed receipt can also show its released-allocation history in JSON/exports.

The screenshot's Delete action is represented by **Review / reverse receipt**, linking to Billing's existing receipt detail and Owner-only correction dialog. That flow requires a reason/current version, reverses the whole receipt and all active allocations, reopens their invoice dues and retains history. It sends no refund and physically deletes no payment records. The report has no mutation route. Users review the full receipt before correcting it; a shared receipt may affect other invoices.

Recorded payment methods remain Cash/Card/UPI/BankTransfer/Other. References are searchable but never used to infer GPay, Paytm or other payment apps.

## API and exports

| Endpoint | Parameters |
|---|---|
| GET `/api/reports/received-pending` | Optional `from`, `to`, `currency`, `q`; `status=Received/All/Reversed`, `sort=date/invoice/client/contact/amount/method`, `descending`, `page`, `pageSize` |
| GET `/api/reports/received-pending/export` | Same filters plus `format=xlsx/csv/json`; all matching pages |

Both endpoints require Owner and an assigned selected branch. Reads use a serializable database snapshot. No schema or business-data write is introduced; exports write the normal audit event. Limits: 100,000 candidate direct allocations per currency, 5,000 export rows and 5 MB. Larger interactive cohorts need a future reporting job; large exports can be narrowed by date/search/status.

XLSX uses numeric Amount/Current received and literal text/contact cells. CSV uses the established formula-safe encoder. JSON `salon.received-pending.v1` retains invoice/receipt/allocation/client IDs, original/current amounts, reversal/release details, scope, timezone, currency and definition notes. Exports use applied filters, rather than draft edits, and ignore pagination. They are report snapshots, not invoice/payment migration backups.

See [verification.md](verification.md) for automated and live verification details.
