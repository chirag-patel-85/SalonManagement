# Phase 3 — Billing, invoices and collections

Implemented on the existing React JavaScript / ASP.NET Core foundation. All data is branch-scoped and persisted through EF Core. UI guidance comes from UI UX Pro Max; fonts, SVG icons, CSS and application calls remain local. The design override is [billing.md](../design-system/salon-workspace/pages/billing.md).

## Delivered workflow

1. Open Billing and create an invoice for an active branch client. Add service quantities, an optional fixed/percentage discount, explicit tax rate and payment terms/notes.
2. Save a draft, review the authoritative totals, and issue it. Drafts can be edited; issued invoices preserve their prices, descriptions and client/branch details.
3. Receive a full or partial payment against an issued invoice. Record separate receipts for split methods. Cash, Card, UPI, BankTransfer and Other are recording labels; non-cash receipts require a transaction reference.
4. Receive an advance without selecting an invoice. Its unused amount stays client credit. Open its receipt from Payments/Advances and apply credit to an outstanding invoice for that client.
5. Outstanding dues show issued invoices with a positive remaining balance. The all-time totals distinguish invoices, collected funds, dues and unused advances; overdue means a due date before today in the branch time zone.
6. Print the persisted invoice/receipt using the local print stylesheet. The browser print dialog can save PDF. Automated email/SMS delivery and a server PDF endpoint are not included.
7. Owner can void a draft/issued invoice or reverse an incorrectly recorded receipt, with a reason. Original records and allocation history stay visible. These are accounting-record corrections and do not initiate a refund or external transfer.

Completed appointments have a Create invoice shortcut. Their saved service/provider/price snapshots are used, with quantity one per appointment item. Pending, checked-in and cancelled appointments cannot be invoiced. Only one non-void invoice may reference an appointment; voiding allows a replacement. Client history links to that client's invoices, receipts and balances.

## Calculation and numbering rules

The user selected **0% default tax with an explicit rate per invoice**. This version uses a single exclusive tax percentage applied after the invoice discount. It does not infer GST components, tax registration, place of supply or tax eligibility.

- Monetary storage is integer minor units (`long`), with two decimal places. Configure a branch currency that uses two decimal places. There is no foreign exchange or mixed-currency allocation.
- Catalogue/appointment unit prices are rounded to two decimals, midpoint away from zero, then multiplied by integer quantity (1–1000). An invoice supports up to 100 catalogue lines.
- Subtotal is the sum of line amounts. A fixed discount is an amount; a percentage discount is rounded once on the subtotal. Discount cannot exceed subtotal. None requires a zero discount value.
- Tax is rounded once on `(subtotal − discount) × rate / 100`. Total is subtotal minus discount plus tax. Rates/entered monetary amounts accept at most two decimals. Final invoice total and each receipt are limited to 1,000,000,000.
- Example: two services at 650 yield subtotal 1300; 10% discount = 130; 18% tax = 210.60; total = 1380.60.
- A zero-total issued invoice is Paid. A draft creates no receivable. Voided invoices create no outstanding balance.
- Invoice due = total minus active allocations. Receipt credit = received amount minus active allocations. Reversed receipts have no credit. Overpayment and overspending credit are rejected; no silent conversion of excess payment into credit.
- Issue date/receipt time are server UTC, displayed in the saved branch time zone. A supplied due date cannot precede the branch-local issue date. No backdating endpoint is provided.
- Numbers are branch-scoped lifetime sequences: `CENTRAL-INV-000001` and `CENTRAL-RCT-000001`. They are assigned transactionally on issue/receipt, never reused after correction, and do not reset annually. Drafts have no invoice number. Fiscal-year or statutory numbering changes require a separately agreed rule.

Service prices are resolved by the server when saving a draft. Editing deliberately refreshes the service snapshots. Issuing preserves saved draft prices and refreshes client/branch identity snapshots. Later master edits do not rewrite issued documents. Completed appointment snapshots are preserved when creating/editing their draft.

## Persistence and integrity

| Table / column | Purpose |
|---|---|
| Invoices | Request key, client and optional appointment/version, draft/issued/void lifecycle, number, identity/currency/time-zone snapshots, discount/tax inputs and calculated minor-unit totals, terms, timestamps/reason. |
| InvoiceLines | Ordered service/description/provider snapshots, quantity, unit price and total in minor units. |
| PaymentReceipts | Immutable receipt amount/method/reference/client snapshots, request key/number, version and optional reversal timestamp/reason. |
| PaymentAllocations | Receipt-to-invoice application amount, request key, timestamp and optional reversal timestamp/reason. |
| Branches.InvoiceSequence / ReceiptSequence | Transactional number counters. |

Composite branch/entity foreign keys prohibit cross-branch links. Unique branch request keys prevent duplicate creates and allocations. Serialized original requests support retry comparison; internal payload storage is unbounded text to accommodate escaped Unicode while user fields retain validated limits. Public responses omit these internal payloads.

All billing mutations take the existing serializable branch database write lock before reading balances or sequence counters. This coordinates across application instances and appointment invoicing, rather than relying on an in-memory lock. Stale version, overlapping application or database contention returns 409. Summary totals are read in one serializable transaction. Payment and allocation amounts are never edited/deleted through an API.

Voiding an invoice marks its active allocations reversed and restores those amounts to their original receipts' credit. Reversing a receipt marks its active allocations reversed and reopens invoice dues. Reversal history stays visible; gross original amounts are retained. Summary totals exclude voided invoices/reversed receipts. All changes write actor/branch audit events in the same transaction.

## API contract

All routes require the Identity session and an active assigned branch selection. All mutations require `X-CSRF-TOKEN`. Owner and Receptionist can create/edit drafts, issue, receive and allocate; **void/reverse require Owner**. Owner never bypasses branch assignment.

| Method | `/api/billing` route | Behavior |
|---|---|---|
| GET | `/summary?clientId=` | All-time invoiced, collected, allocated, outstanding, advanceCredit, overdue, draftCount, currencyCode. Optional branch client. |
| GET | `/invoices?clientId=&status=&q=&page=&pageSize=` | Paginated invoices; status Draft, Issued, Void, Due or Paid; search number/client/phone. |
| GET | `/dues?clientId=&q=&page=&pageSize=` | Issued invoices with a positive due. |
| GET | `/invoices/{id}` | Persisted document, calculated balance and allocation history. |
| POST / PUT | `/invoices`, `/invoices/{id}` | Create/edit a draft. |
| POST | `/invoices/{id}/issue` | `{version}` → immutable numbered invoice; repeat issue returns the issued document. |
| POST | `/invoices/{id}/void` | Owner `{version,reason}` → retained void document; release allocations to credit. |
| GET | `/payments?clientId=&availableOnly=&q=&page=&pageSize=` | Receipts; optional unused-credit filter; search receipt/client/phone/reference. |
| GET | `/payments/{id}` | Receipt and allocation history. |
| POST | `/payments` | Receive funds, optionally allocate the whole amount to one invoice atomically. |
| POST | `/payments/{id}/allocate` | Apply an existing receipt's credit to an invoice. |
| POST | `/payments/{id}/reverse` | Owner `{version,reason}` → reverse erroneous receipt and its active allocations. |

Paging defaults to 25, max 100. UUIDs from another branch return 404; no selected branch returns 409; lost branch access returns 403. Validation returns Problem Details, with field errors where available.

```json
{
  "clientId": "<branch-client-uuid>",
  "requestId": "<new-uuid-retained-on-retry>",
  "lines": [{ "serviceId": "<branch-service-uuid>", "quantity": 2 }],
  "discountKind": "Percent",
  "discountValue": 10,
  "taxPercent": 18,
  "dueOn": null,
  "notes": ""
}
```

For an appointment draft, supply `appointmentId`, its client, and `lines: []`. Draft updates retain requestId and include version. Payment input: `{clientId,requestId,amount,method,reference,notes,invoiceId?,invoiceVersion?}`. Allocation: `{invoiceId,requestId,amount,invoiceVersion,paymentVersion}`. Correction reasons must contain 5–500 trimmed characters. Identical create/allocation retries return the existing document; changed content with the same key returns 409. A correction retry with the same reason returns the corrected record.

## Upgrade and verification

Both provider migration histories add Phase3Billing and BillingPayloadStorage. Fresh and existing Development SQLite databases migrate at startup; a backup of the local Phase 2 database was saved under ignored App_Data first. Existing operational records are retained. Production neither auto-migrates nor seeds.

Deploy through EF or review/apply [phase-3-sqlserver.sql](schema/phase-3-sqlserver.sql), which includes earlier phases. SQL Server migrations were generated and model-checked, **not applied to a live SQL Server**. Validate them and provider-specific concurrency on a configured server before production. SQLite integration tests are not proof of SQL Server runtime behavior.

The full backend suite has 40 passing tests and the frontend 26. Coverage includes snapshots, rounding, draft edits, permissions/CSRF, cross-branch/client rejection, partial/split collections, advances, allocation retries, stale versions, competing payment/credit requests, corrections, overdue balances, appointment invoice uniqueness Unicode receipt notes and an additive Phase 2 upgrade. See [verification.md](verification.md) for live browser checks.

Product/package/membership invoice lines, coupons, reward/wallet redemption, partial credit notes, actual refunds/payment gateways, statutory tax layouts, exports, automated delivery and consolidated financial reporting remain later work. This release supports the requested service billing and collection workflow.

## Selection UI update

Client and service selection use a single server-searched autocomplete, including client selection for advance receipts. Client search matches name/phone, service search matches name/code/category, and advance allocation searches outstanding invoice numbers. Suggestions are bounded to 20 with a prompt to refine larger matches. Typed text alone is not a selected record. Keyboard arrows/Enter select, Escape closes suggestions, existing locked selections are restored and stale requests are ignored. Small fixed lists retain native dropdowns. This user preference is recorded in the shared operations design guidance for future work.
