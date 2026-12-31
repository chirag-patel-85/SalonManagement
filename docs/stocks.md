# Current and expired stocks

Products & stock now opens a persistent React workspace with Available stock and Expired stock views. It follows the existing local design tokens, accessible autocomplete, named horizontal table regions and responsive forms. No reference-site images, URLs or credentials are used by the implementation.

## Implemented behavior

- Available stock groups remaining quantities by product across lots that are undated or expire today/later in the branch timezone. Unknown expiry is explicitly labelled. Zero balances are omitted.
- Expired stock lists individual remaining lots with lot number, product, quantity/total pack content, optional purchase price, sale price and expiry date. Expiry before the branch's current date is expired; it cannot be sold.
- Search product/lot text, product autocomplete, expiry range, column sorting and 10/25/50/100-row pagination. Filter/Clear controls and no-result recovery are available. History and filters remain branch scoped.
- View history shows dated opening/vendor-purchase credits, product bill debits and bill-void credits, source/client, lot, quantities and pack totals. Purchase movements link to their saved receipt through Add stock. Invoice movements link to `#/workspace/billing?invoice=<local invoice ID>`, opening the exact saved invoice. Opening imports do not invent historical invoices or vendors.
- Operational staff can read stock/history and bill products. Owner-only import/export and vendor-purchase posting controls are enforced by the API, with existing login, branch, CSRF and provider restrictions.

## Source workbook and opening imports

The supplied `Grooming Lounge (2).xlsx` contains one Sheet1 with **320 data rows**, matching the available-stock screenshot count. Headers are Sr no., Product name, Available in stock and Sale price. Names are unique in this file. Units include ML, L, Gram, Pcs, Pkt and MG. The parser reads the original product name and decimal pack quantity from strings such as `12 (4,200 ML)` and `1 (1.000 L)`; it does not convert litres to millilitres or assume the product-name suffix is authoritative. Raw source cells stay in source metadata. Two rows contain fractional counts (including 107.49166666667); counts are retained exactly. Pack size is derived from reported total content divided by count, rounded to 12 decimals, rather than inferred from the product-name suffix. Source inconsistencies are retained; displayed content uses six decimal places.

The report omits stable product IDs, lots, expiry, purchase costs, vendor details and transaction history. Each selected row becomes a product/opening lot and an opening movement. Missing expiry, lot and purchase cost remain unknown, not fabricated. Expired lots need a separate dated lot export/import. Stock imported with unknown expiry is available to billing, clearly labelled in the stock screen; verify it before use.

Import accepts native XLSX, CSV/TSV and versioned JSON up to 5 MB / 5,000 rows. XLSX is handled by the existing Open XML SDK, without formula execution, with macro/formula and expanded-size checks. Money is non-negative with two decimals; stock quantities support twelve decimals; inferred pack sizes are rounded to twelve decimals, with raw source values retained. Negative quantities, invalid numbers/dates, duplicate identities and inconsistent same-product pack/unit/price definitions are rejected. A native header-only lot template is downloadable.

Preview persists a branch/user-specific review for 24 hours. Ready rows are preselected; Invalid, Conflict and AlreadyImported rows are labelled. Commit rechecks all selected rows under the branch transaction lock and rolls back all of them on conflict. Request/selection replay is stable. Existing source keys are compared against the original import fingerprint, so retrying an original report after sales does not replenish stock. Changed source quantities or definitions require reconciliation and do not silently overwrite current stock.

Use a consistent Source system. A source ID is preferred; otherwise a stable hash of product name, lot and expiry identifies the opening row. Report serial numbers remain metadata, not product identities. New source IDs/lot identities represent additional opening lots: importing the same balances under different identities can duplicate inventory. Explicit branch remapping is available; currency mismatch is blocked. Existing product pack/unit/sale-price conflicts require review; no automatic master price changes are performed.

## Export and migration boundaries

Export ignores screen pagination and includes all matching rows in the selected tab, limited explicitly to 5,000 rows / 5 MB:

- Matching stock report: XLSX/CSV in the available or expired report layout.
- Matching migration lots: XLSX/CSV/JSON with product, remaining quantity, pack size, unit, prices, lot, expiry, source identity, branch, currency and raw source metadata. JSON schema is `salon.stock.v1`. This is the preferred format for reliable round trips, including literal formula-like text.

Export available and expired lots separately to migrate both populations. These exports are opening-balance snapshots at export time; depleted lots and the historical movement ledger are not transferred. On a fresh site the imported remaining quantity becomes the new opening quantity. Re-importing a changed snapshot into an already operating branch conflicts rather than adjusting stock. Full purchase, vendor, consumption and historical invoice migration remain separate work.

CSV escapes spreadsheet formula-like text; native migration CSV reverses its own escaping. XLSX cells are literal values. Report CSV is a human-facing report; use migration files to preserve all fields and literal text.

## Billing integration and integrity

Invoice lines now support exactly one service or product at the application boundary. Existing service invoice IDs, service references and totals are preserved. Product selection uses autocomplete alongside services; whole-pack quantities are accepted for sales. Product name and sale price are snapshotted when the draft is saved. Tax retains the agreed per-invoice default of 0%.

Drafts do not reserve or deduct stock. Issue takes the existing serializable branch write lock, checks active products and unexpired quantity, then deducts lots in earliest-expiry order, followed by undated lots. Insufficient or competing stock rolls back the invoice number, status and all stock writes. Repeated issue is idempotent. Voiding restores the exact lots through retained reverse movements, once; a restored lot may now be expired and remains excluded from sale. Payment receipt reversal changes the financial ledger only, not physical stock.

Stock quantities and pack sizes use decimal(28,12); money uses integer minor units. Server calculations use decimal arithmetic. StockProduct, StockLot, StockMovement and StockImportBatch have branch/entity composite foreign keys, source identity uniqueness and version tokens. InvoiceLines.ServiceId becomes nullable and ProductId is added; stock movements retain branch-safe invoice/lot links. Both providers have StockInventory and StockPrecision migrations; the precision upgrade converts existing milliunits without discarding balances and rejects stale previews from the prior format. SQLite rebuilds InvoiceLines as needed to change nullability. Back up before deployment. Down migrations remove inventory and are not an operational undo flow.

Local backup: `App_Data/salon-development.pre-stock-backup.db`. Review [SQL Server script](schema/stock-sqlserver.sql) before deployment. Live SQL Server execution and concurrency remain deployment verification.

## API

All stock routes require a selected branch and existing session/CSRF protections for writes.

| Method and path | Behavior |
|---|---|
| GET `/api/stock/` | tab=available/expired, q, productId, expiresFrom, expiresTo, sort, descending, page, pageSize |
| GET `/api/stock/products` | Product autocomplete; availableOnly=true limits billing suggestions to stocked unexpired products |
| GET `/api/stock/products/{id}` | Safe product lookup |
| GET `/api/stock/products/{id}/history` | Optional lotId, page/pageSize; validates product/lot/branch association |
| GET `/api/stock/export` | Owner; same filters, format=xlsx/csv/json, scope=report/migration |
| GET `/api/stock/import-template` | Owner; native XLSX lot template |
| POST `/api/stock/imports/preview` | Owner; fileName, content, sourceSystem, sheetName, allowBranchRemap. XLSX content is base64 |
| POST `/api/stock/imports/{id}/commit` | Owner; requestId, selectedRows |

Invoice create/update lines accept `{serviceId, quantity}` or `{serviceId:null, productId, quantity}`. Issue/void use existing billing routes and correction permissions. Interactive stock summaries support up to 50,000 branch lots; larger installations need batched/materialized reporting.

## Validation

Twelve integration tests cover source-compatible XLSX and pack parsing, expiry boundaries/filters/paging, FEFO/void/replay, stock conflicts, concurrent issue, duplicate product lines, atomic selected imports, native format round trips, role/branch/CSRF and export/history scoping. Six stock UI tests plus two billing tests cover tabs, filters/sort/page, history invoice link/date, report versus migration export, selected import/error preservation, permissions, product autocomplete and exact invoice deep links. Full suite: 106 backend / 71 frontend tests passed. Production build, Release publish, both EF model checks and SQL Server script generation passed. Live evidence is recorded in verification.md.

Vendor receipts are now implemented through [Add stock](purchasing.md). Native lot backups include an optional Lot sale price, separate from the product master sale price, and retain it when importing opening balances. Purchase receipts themselves require their own document migration; stock backups remain balance snapshots.
