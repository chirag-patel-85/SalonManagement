# History report

Reports → History provides Appointment, Billing and Wallet / client advances views based on existing persistent records. Each tab supports date filters, search, sorting, 10/25/50/100-row pagination and XLSX/CSV/JSON export for every matching page. Assets remain local. Owner and an assigned selected branch are required.

## Appointment history

Dates filter scheduled Appointment.StartsAtUtc in the selected branch timezone. Date of booking uses CreatedAtUtc. All current appointment statuses are retained, including cancelled bookings and future appointments. Default is branch today; date ranges support 1–366 inclusive days between 1900 and 2100. Future appointments are supported even though financial tabs stop at today.

Client/contact come from current client records; appointments do not save a historical client/contact snapshot. Service/provider names and prices are saved AppointmentItem snapshots. Booking estimates retain four decimals and use the current branch currency as a display label because appointments have no saved currency. Estimate totals include all matching statuses; they are not revenue or outstanding debt.

Linked invoices require the actual Invoice.AppointmentId. Similar client names, contacts, dates or services do not establish a relationship. Unbilled appointments display Not billed. Each linked invoice retains its own currency, status, amount and current payment allocations. Voided and replacement/draft invoices can be reviewed without duplicating the appointment row. Issued-only financial totals group by currency; mixed currencies are never added together. The appointment cohort is not filtered by invoice currency or invoice dates.

View / manage appointment opens the exact booking through the new appointment URL shortcut. Its existing lifecycle, rescheduling and concurrency rules apply. Closing or editing the linked detail clears the shortcut. Invoice and receipt links open their saved Billing documents. No appointments are physically deleted by History and no messages are sent.

## Billing history

Billing rows use the same saved-invoice calculation as Billing report. Dates use issue time, or creation time for drafts/voided drafts without an issue time. All statuses are shown; issued-only financial totals exclude drafts and voids. Date ranges support 1–366 days through today. Currency is explicit.

Client/contact, service/product labels, provider names and document numbers are financial snapshots. Paid/pending use current active allocations; shared receipts contribute only the amount allocated to this invoice, not their face amount. Later payments can change the current balances for historical bills. Reversed/released allocation history remains available through exact receipt/invoice links.

Appointment advance is Unavailable because the current model does not record appointment-specific deposits. General client advances are not assumed to be booking deposits. Issued invoice edit/delete is represented by existing Billing review/correction actions; draft editing, invoice void and receipt reversal retain existing permissions and version checks.

## Wallet / client advances

The user selected **client advance history, clearly labelled as advances**. This tab is a receipt cohort with current available credit; it does not claim to be a separate wallet/recharge ledger, event statement or period closing wallet balance.

It includes receipts with an original advance portion, plus receipts whose allocations were released (for example after an invoice void or receipt correction). A direct fully allocated receipt with no released allocation is excluded. Original advance is receipt amount less original direct allocation amounts identified by the saved original-invoice/request evidence. Current available is receipt amount less active allocations, or zero after receipt reversal. Original direct payments released by a void may therefore have original advance zero and currently available credit above zero. Later reuse of that credit changes availability without creating another receipt.

Dates filter the original receipt collection date. Applying/releasing/reversing credit on another date does not change its cohort. Rows expose receipt face amount, original advance, currently available credit, method/reference/status/notes and invoice allocation/release history. Links open the exact receipt and related invoices. Footer values are scoped to all matching receipts in the selected currency and dates; they do not represent all client credit outside that cohort.

## Search, exports and API

Search matches client/contact/status/notes, saved service/provider labels, invoice/payment numbers, amounts/methods/references and advance allocation invoice numbers. Sorting supports date, booking date, client and amount (booking estimate, invoice total or current available advance for the respective tab). Filters preserve invalid input and report errors; Clear restores today and branch currency in the current tab. Switching from future appointments to a financial tab resets dates to today with an explicit notice. Report navigation carries applied dates/currency.

| Endpoint | Parameters |
|---|---|
| GET `/api/reports/history` | `tab=appointments/billing/wallet`, `from`, `to`, `currency`, `q`, `sort=date/booking/client/amount`, `descending`, `page`, `pageSize` |
| GET `/api/reports/history/export` | Same filters plus `format=xlsx/csv/json`; all matching pages |

Reads use serializable database snapshots. No schema change or business-data write is needed; exports write the usual audit metadata. Limits: 50,000 candidate appointments, linked invoices or receipts per branch/currency, 5,000 matching export rows and 5 MB. Larger interactive branches need a future reporting job; exports can be narrowed with dates/search.

Tabular exports retain source IDs, metadata, saved labels, literal contacts/text, numeric booking/invoice/advance amounts and explicit currency/status. Appointment rows with multiple invoices retain separately labelled invoice balances instead of summing currencies into a numeric column. CSV uses the shared formula-safe encoder. JSON `salon.history.v1` preserves nested services/invoices/payments/allocations/release details and all-match grouped totals. Exports use applied filters rather than unsubmitted changes. They are snapshots, not migration/import backups or a full audit-event ledger.

See [verification.md](verification.md) for final validation and live-data limits.
