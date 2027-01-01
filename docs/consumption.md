# Product consumption

Products → Product consumption records products given to service providers or used generally in the salon. Owner and selected-branch authorization apply throughout. Product/provider pickers use the shared autocomplete, all assets remain local, and records persist in both supported databases.

## Add and stock allocation

Add up to 100 rows with product, quantity, Packs/Content mode, service provider and optional remarks. Choose Salon use without a provider explicitly for general usage. Date/time uses the selected branch timezone; future dates are rejected. Review the estimated deductions, then confirm. Server validation rechecks product/provider versions, active status, quantity precision and current stock. A submission is atomic; one invalid or unavailable row rolls back every row. Retrying the same request/payload returns the same entry IDs without consuming twice.

Packs means whole or fractional containers. Content uses the catalogue product's own unit: for a 120 ML bottle, 60 Content means 60 ML = 0.5 packs. There is no implicit conversion between L/ML, grams or pieces. Quantities accept up to 12 decimals and 1,000,000,000; converted pack quantity has the same maximum. Content deductions round upward to 12 pack decimals so rounding cannot understate usage. For example, 10 ML from a 120 ML bottle deducts 0.083333333334 packs. The entered quantity and resulting pack deduction are both retained.

Only current unexpired or undated lots may be consumed. Allocation uses earliest expiry, then creation time and lot ID. Known expired stock is excluded. Stock quantities, consumption records, lot debit movements and audit snapshots save together under the existing serializable branch write lock shared with billing and purchases. Repeated product rows are checked against their combined demand, and concurrent consumption cannot oversell.

Each entry retains product name/pack/unit, provider name/code, entered quantity/mode, converted packs, consumption timestamp, assigned-by label, recording user and remarks. Later master edits do not rewrite these snapshots. Current stock history displays Consumption debits and Consumption reversal credits with a link to the exact entry. An entry links back to that product's stock history. Service provider rows link to their filtered Product usage history.

## History, corrections and cancellation

Search product/provider names, provider code, remarks or assigned-by label. Filter by product, service provider, date range in branch timezone and Recorded/Cancelled/All state. Sort by product, provider, deducted packs, assigned by or consumption time. Pagination supports 10/25/50/100 rows. Export uses all matching records across pages.

View opens entry details and retained revisions. Edit requires the current version and a correction reason. It returns the original allocation to exactly the same lots, then allocates the replacement using current eligibility/FEFO. If the replacement fails, the original entry and allocation remain unchanged. Corrections require active product/provider choices and enough unexpired stock even for backdated entries; they do not reconstruct historical inventory eligibility.

Delete requires a cancellation reason and current version. It credits the original lots, marks the entry cancelled and keeps revisions/movements. Cancellation can return stock to an expired lot; it remains expired and unavailable for new use. Cancelled rows cannot be edited or cancelled again. This preserves an audit trail rather than removing posted usage.

## Export and import

Exports: native XLSX, CSV or versioned JSON (`salon.consumption.v1`) with product/provider references, pack definition, entered quantities, timestamps, assigned-by label, remarks, active state and source provenance. Values are literal, including formula-like text. Active/current profiles can be migrated independently of cancelled audit records. Exports represent the current entry state, not a replay of all original lot allocations or revision snapshots.

Imports accept XLSX, CSV/TSV or native JSON, up to 5 MB / 5,000 rows. Download the sample in the import dialog. Columns include Product, Quantity, Quantity mode, Pack size, Unit, Service provider, Provider code, Assigned by, Date / Time, Remarks and Source ID. If mode is missing, choose the explicit fallback Packs or Content before previewing. Blank provider means salon use. No missing product/provider master is silently created.

Resolve products by local ID or unique name, and providers by local ID, unique code or unambiguous name. Native cross-branch files require explicit remapping using names/codes. Product pack/unit mismatches and missing/ambiguous providers are invalid. Import the catalogue and providers first. ISO date/time with UTC offset is preferred; branch-local yyyy-MM-dd and dd-MM-yyyy hh:mm:ss tt are also supported. Excel date cells retain both date and time, including 1900/1904 date systems; ambiguous/nonexistent local times require an offset.

**As requested, every active imported row deducts current stock. There is no history-only import mode.** Preview shows entered quantity, pack conversion, proposed deduction, current available packs, source labels/remarks and row errors. It does not reserve stock. Confirmation explicitly acknowledges deduction; commit checks the entire selected set together. Insufficient stock rejects all selected rows. Import opening balances from before the consumption entries. Combining an already-reduced current balance with its prior usage history would deduct that usage again; reconcile migration totals in staging first. Backdated records still consume eligible stock available now.

Source system/ID identifies an event. Identical repeated imports are AlreadyImported and do not deduct again; changed events conflict and must be corrected through the versioned workflow. When Source ID is missing, a stable identity is derived from product, provider and consumption timestamp; quantity/remark changes then conflict. Give separate identical events distinct source IDs. Duplicate identities in a file are rejected. Cancelled native rows are retained as cancelled audit history with zero net deduction; this does not introduce an optional history-only mode for active records.

Commit requires the previewing user, unchanged master versions and distinct selected rows. A stable commit request/selection supports retry; changing a committed selection/request is rejected. Previews expire after 24 hours. Imports retain raw source metadata and original assigned-by labels, while the actual posting user is separately audited. No populated source consumption workbook was supplied; this adapter is verified with synthetic screenshot-field layouts and native backups. Reconcile a real export before production migration.

## API and schema

| Endpoint | Behavior |
|---|---|
| GET `/api/consumption/?q=&productId=&providerId=&from=&to=&active=&sort=&descending=&page=&pageSize=` | Branch history, filters, sorting and pagination |
| POST `/api/consumption/` | Atomic multi-row usage with request identity |
| GET `/api/consumption/{id}` | Entry details |
| GET `/api/consumption/{id}/history` | Retained revision snapshots |
| PUT `/api/consumption/{id}` | Versioned correction with reason |
| POST `/api/consumption/{id}/delete` | Versioned cancellation and lot restoration |
| GET `/api/consumption/products` and `/products/{id}` | Safe product/version/available-stock autocomplete |
| GET `/api/consumption/providers` and `/providers/{id}` | Safe provider/version/code autocomplete |
| GET `/api/consumption/export?format=xlsx` | Matching XLSX/CSV/JSON export |
| GET `/api/consumption/import-template` | Sample XLSX |
| POST `/api/consumption/imports/preview` | Mapping, validation and proposed stock deductions |
| POST `/api/consumption/imports/{id}/commit` | Atomic selected-row posting |

ProductConsumptions stores master links, immutable per-revision snapshots, exact decimal(28,12) quantities, timestamps, actor labels, provenance and current version/state. ConsumptionChanges retains revision snapshots, reason and actual user. ConsumptionSubmissions stores request/payload and returned IDs. ConsumptionImportBatches stores actor, versioned preview, selection/request and commit results. StockMovements adds nullable ConsumptionId and ConsumptionRevision. Composite branch foreign keys protect product/provider/lot/entry links; source identity and request indexes prevent duplicates.

Both providers have ProductConsumption migrations. Back up first; SQLite rebuilds StockMovements to add its new foreign key. Keep `App_Data/salon-development.pre-consumption-backup.db` for recovery. Review [SQL Server deployment script](schema/consumption-sqlserver.sql) before deployment. Production startup does not apply migrations; live SQL Server execution remains a deployment check. Transfer, waste accounting, service recipe automation and consumption costing are separate scope.
