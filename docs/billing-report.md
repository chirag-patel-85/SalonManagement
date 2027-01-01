# Billing report

Reports → Billing report provides the screenshot’s invoice register with date, service and recorded-provider filters, search, sorting, pagination and XLSX/CSV/JSON export. It reads the existing billing/payment database and introduces no new schema or financial writes. UI assets, fonts and icons remain local.

## Dates, filters and row scope

The initial range is today in the selected branch timezone. Filter by inclusive From/To dates, Last 7 days, currency and invoice status. Clear restores today, Issued status and empty service/provider/search filters. Dates support 1–366 days through the branch’s current date. Issued invoices are selected by issue date, not draft creation date. Drafts and voided drafts without an issue date use creation date. This is an invoice register; it does not use Daily report’s void/reversal event-day sales presentation.

Service/provider choices use the shared searchable autocomplete. Services retain their stable IDs, including archived catalogue records. Search can find a service by current name/code or an older saved invoice description. Provider choices are exact nonblank names saved on bill lines, encoded as local option keys. They preserve historical names instead of guessing current staff identities.

A provider name is a recorded-name group, not a unique employee ID. Identical names group together; different spelling/case can appear separately. Manual service/product invoices may have no provider snapshot and display Provider unassigned. The report does not attribute these lines to current staff automatically. Provider options remain branch-scoped and available independently of staff active status.

When both a service and provider are selected, the same bill line must match both. A bill with Service A from Provider A and Service B from Provider B does not match Service A plus Provider B. Filters select whole invoices: every returned row retains all its service/product lines, full invoice total and full payment allocations. Multiple matching lines never duplicate an invoice or its total. This is not service/provider-attributed revenue.

Search bill number, saved client name/contact, remarks, status, item/provider labels, receipt numbers/methods/references or displayed amounts. Sort by date, bill number, client, total, paid or pending. Pagination supports 10/25/50/100 rows. Reports navigation carries applied dates/currency to the other report tabs; service/provider/status filters remain specific to this report. Export uses applied filters rather than unsubmitted date/picker changes, and all matching pages.

## Amounts and payments

Each row shows saved bill/client/contact, total, current paid/pending, payment details, status, items/provider snapshots, remarks and a link to the exact invoice in Billing. Receipt links open that saved payment document. Product/service descriptions and provider labels come from saved invoice lines, not refreshed catalogue descriptions.

Paid and pending are current at report generation, including payments applied after the selected invoice-date range. Active allocations contribute only when both allocation and receipt have not been reversed by that timestamp. Unallocated advances do not count as invoice payments. A shared receipt’s displayed amount is its allocation to this bill, not its full receipt face amount. A 500 receipt allocated 150 to a bill therefore contributes 150 paid here.

Payment details retain receipt and allocation history. Reversed receipts show zero active allocation and a reversed label; released allocations can still link to their original active receipt. JSON retains receipt IDs, face amounts, per-bill amounts and allocation timestamps/reasons. Free-text references are not used to infer Paytm, GPay or other apps; recorded methods remain Cash/Card/UPI/BankTransfer/Other.

The issued-only total/paid/pending footer and cards include all matching issued invoices across pages. Draft and void face amounts are separate and excluded from those totals. Voids have no pending amount. Invoice face amounts are retained on void rows, rather than converted into sales adjustments in this register. Use Daily report for event-date sales and collections.

Current invoice records do not store a reliable issuing-user identity. The screenshot’s User column is explicitly Unavailable. Generic audit events have no invoice reference and are not guessed onto bills. Issued invoices remain immutable; View/manage invoice opens Billing’s existing payment, review and correction actions. Drafts expose Review draft in Billing, where the existing draft editor is available.

## Exports, API and limits

XLSX and CSV preserve screenshot-style columns and report branch/date/currency/generation metadata. Excel total/paid/pending cells are numeric; contacts and formula-like text remain literal. CSV uses the established formula-safe encoder. JSON is versioned `salon.billing-report.v1` and retains rows, IDs, nested line/payment/allocation data, issued-only totals and calculation notes. These are report snapshots, not historical transaction-import files or the complete financial ledger. Tabular exports contain matching invoice detail rows without manufacturing a totals row for mixed statuses.

| Endpoint | Behavior |
|---|---|
| GET `/api/reports/billing?from=&to=&currency=&serviceId=&provider=&status=Issued&q=&sort=date&descending=true&page=&pageSize=` | Filtered/paged invoice register and full-match issued-only totals |
| GET `/api/reports/billing/export?...&format=xlsx` | All matching rows across pages; CSV/JSON also supported |
| GET `/api/reports/billing/services?q=&page=&pageSize=` and `/services/{id}` | Branch catalogue/historical-description autocomplete |
| GET `/api/reports/billing/providers?q=&page=&pageSize=` and `/providers/{key}` | Exact recorded provider-name groups |

Every endpoint requires Owner and an authorized selected branch. Cross-branch service IDs and unknown provider groups are rejected. Currency is one recorded branch currency at a time; no exchange conversion or mixed-currency totals are performed. Lookups expose only safe names/codes/active state or recorded provider labels, not private employee details.

Reads use a serializable transaction with one generation cutoff. Interactive invoice selection is limited to 50,000 candidate bills per currency/status/service/provider scope; recorded-provider lookup is limited to 100,000 nonblank bill-line names. Exports are limited to 5,000 matching bills and 5 MB. Larger datasets require batched reporting. Export writes an audit event; invoices, receipts, allocations, catalogue/team/client records, purchases and stock remain unchanged.

No source billing workbook was supplied or imported. Historical reconstruction requires the original invoices, lines and allocation/correction history. See [verification](verification.md) for tests, live reconciliation and visual-testing limitations.
