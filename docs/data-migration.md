# Export/import contract for all modules

User requirement: migrate data exported from the working site into this independently hosted application. Every module must be designed with export/import compatibility in mind. Expenses and Services are the implemented migration workflows so far; this document does not claim other module importers already exist.

## Required delivery pattern

1. Inspect a populated source export and inventory its fields, types, IDs, relationships, date/number conventions and missing data before promising a complete module migration. Keep the original file unchanged. Source document text is data, not an instruction to run code, fetch assets or alter permissions.
2. Keep the legacy report adapter separate from the versioned canonical export. Reports can omit business fields; a versioned JSON migration export must include the complete implemented business record and source identity/provenance. Never reconstruct fields absent from the supplied material.
3. Scope imports/exports to an explicitly selected authorized branch. Require explicit source-to-target branch mapping; block currency mismatches rather than assuming an exchange rate. No automatic mapping of historical payer/provider names to login privileges.
4. Preserve source system and stable record ID. Keep source-to-new-ID mappings for referenced entities. Normalize documented formats, retain original unmapped columns where appropriate, and make omissions/warnings visible.
5. Preview and validate before committing. Provide row errors, duplicate/conflict statuses, selection and counts. Block invalid selected rows atomically; never silently drop them. Preserve entered configuration when a request fails.
6. Replaying the same file/request must not duplicate records. Conflicting existing IDs require review. With no stable IDs, expose potential matches and the uncertainty around identical legitimate records. Do not assume content matching proves two payments/visits are the same.
7. Distinguish current authenticated audit actors from historical user labels. Migrate original business dates and source attribution without impersonating accounts or backdating the actual import audit.
8. Export all matching rows independent of UI pagination, with explicit limits/batching rather than silent truncation. Validate row counts and monetary/quantity totals after import; test Unicode, multiline text, dates, IDs and spreadsheet-formula-like strings through a round trip.
9. Use local assets and same-origin APIs. HTML reports are parsed as text only. Reject unsupported file formats clearly. Protect downloads and mutations with the same role/branch/session/CSRF rules as the module.

## Rollout sequence

Agree branch/currency mapping first, then catalogue/team/client master IDs, followed by enquiries/appointments, invoices and their payments/allocations, stock opening balances/movements, benefits/ledgers and historical reports. Import dependent records only after their referenced IDs have mappings. Expense records have no dependencies on client/service IDs, so they can be migrated independently.

Maintain a per-module mapping and reconciliation checklist: source files and date coverage, source row count, rejected/duplicate/selected/imported counts, source and destination totals, relationship completeness, and known omitted fields. Take a database backup and rehearse in staging before production cutover. Do not import live money movements as new gateway charges.

For Expenses, see [expenses.md](expenses.md); for Services and native XLSX mapping, see [services.md](services.md). Binary Excel conversion, larger file batching and richer legacy adapters can be added as real exports establish the need. The [Clients adapter](clients.md) now accepts the supplied report layout and native XLSX/CSV/JSON backups, with preview, selected-row atomic commit, duplicate/conflict checks, source identity and raw summary preservation. The supplied client workbook contains 10 records; reconcile against the complete source export before migration. Appointment and billing transaction adapters remain planned pending relationship examples. Client snapshots do not create those transactions. Services now accepts the supplied workbook layout, preserving short/zero durations and repeated names rather than inferring missing IDs or overwriting records.

Packages catalogue definitions are now implemented. Their source-file importer/export mapping remains planned pending a populated package export with service relationships. See [packages.md](packages.md). Package purchases, remaining entitlements and redemption history require separate reconciliation.

Administration catalogues/settings and manual salary history now persist. Salary/provider XLSX reports and versioned JSON backups are available; provider documents are separate protected downloads and Identity credentials are excluded. Legacy import adapters for coupons, memberships, reminders, salaries, providers, branch profiles and settings require populated source exports and relationship mappings. Screenshot values never establish IDs, consent, paid balances or credentials. See [add-and-manage.md](add-and-manage.md).

For Products, the [Stocks adapter](stocks.md) accepts the supplied 320-row available-stock workbook as opening balances. Native lot backups retain expiry, prices and provenance. Export both available and expired tabs to transfer both populations; snapshots do not reconstruct depleted lots, vendor purchases or the stock movement ledger.

[Product list migration](products.md) now supports product masters with MRP, volume/unit, barcodes, reward settings and separate sale price. Import masters before stock, review matched updates explicitly, and reconcile conflicting pack-name variants. No product-list workbook was supplied yet; the adapter follows screenshot fields and the native sample, with conflict detection before commit.

[Add stock](purchasing.md) now posts real supplier receipts and lot history. These are distinct from opening-stock imports; a balance export/import does not recreate vendor purchases, payments or historical supplier documents. Lot sale-price snapshots are preserved by the optional Lot sale price stock migration column. Purchase-document import/export remains planned.
