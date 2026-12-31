# Product list

The Product list is available from Products & stock through the Products navigation links: Current stocks / Product list. It shares the existing StockProducts masters, branch/session rules, local design tokens and assets. It does not create a parallel catalogue or use reference-site URLs/images.

## Implemented functionality

- Add: product name, MRP, volume, unit, optional barcode and reward points on purchase. Billing sale price is a separate optional field, defaulting to MRP only when creating a new product.
- Edit: versioned updates; existing sale price is retained unless explicitly changed. Stock products upgraded from the previous module retain unknown MRP, rather than copying a sale price into MRP. Empty barcodes stay optional; nonempty barcodes are unique within the branch, including archived products. Barcode text retains leading zeros.
- Delete is recoverable archive. Archived products are removed from new billing suggestions, with stock quantities, movement history and issued invoice snapshots retained. Restore is available in Archived products. Stock still appears in stock reporting so quantities cannot disappear through catalogue deletion.
- Search by product name/barcode, fixed unit/status filters, sorting across name/MRP/volume/reward/barcode/sale price, and 10/25/50/100-row pagination. All products includes archived records.
- Owner-only create/edit/archive/restore/import/export. Other operational accounts can read the product catalogue. Provider accounts keep their existing own-schedule restriction.

Product names are unique within a branch under the existing stock model. Use a distinct name for each pack variant. Volume and unit become immutable after any stock lot or invoice-line activity, including depleted lots and drafts; this protects the meaning of historical quantities. A different pack needs a separate product. Rename, MRP, sale price, barcode and reward settings can change without rewriting issued invoices. Reward points are catalogue configuration; this module does not create a client reward ledger.

## Import and export

XLSX, CSV/TSV and versioned JSON imports support up to 5 MB / 5,000 records. A native XLSX sample contains Product name, Sale price, Volume, Unit, optional MRP, Barcode and Reward points. Legacy MRP-only exports are also supported. Product name / Name, Volume / Pack size and Reward / Reward points on purchase aliases are accepted. A combined volume such as `120 ML` can supply its unit. Ordinary legacy input needs at least one of MRP or Sale price. Sale-price-only records retain unknown MRP; matched updates preserve an omitted/blank legacy MRP. Neither price is silently copied into the other on updates; native backups can retain an unknown MRP or pack definition from the existing stock catalogue.

MRP and sale prices support two decimal places; volume supports twelve; reward points are whole numbers. Supported form units are ML, L, GRAM, PCS, PKT and MG (common plural aliases are normalized). Values are validated server-side. XLSX formulas/macros and oversized archives are rejected through the existing Open XML reader. Barcode cells are literal text in exports; a leading zero already discarded by a source spreadsheet cannot be reconstructed.

Preview classifies each row as Ready, ReadyUpdate, AlreadyImported, Invalid or Conflict. Only valid new/update rows can be selected. Duplicate names, source identities, barcodes and multiple rows mapping to one existing product are flagged. A persistent review belongs to its branch and previewing owner and expires after 24 hours.

Existing rows match by source identity, exact product name or unique barcode. Different trailing pack labels on the same base name/pack are flagged for explicit reconciliation, not guessed merging. Import product masters first and use consistent product names/units when importing stock. The supplied Grooming Lounge (3).xlsx has 1,296 rows with Product name, MRP, combined Volume, Reward and Barcode. This layout is supported. A live preview found 1,273 Ready and 23 Invalid rows: 12 zero-volume errors and 13 duplicate-name/source errors, overlapping on two rows. Duplicate names and zero/unknown source volumes are flagged for correction; no product names or pack sizes are invented. No real products were committed; row details are in ignored artifacts/product-import-review.json.

Matched changes require the explicit Allow updates to matched products after review option. Previews use the price-mapping v2 envelope; older saved previews must be reviewed again. Preview captures each target version; commit rechecks it, all uniqueness rules and pack locks under the branch transaction lock. A conflict rolls back the entire selected set. Request/selection replay is idempotent. Unchanged rows are skipped. Source identity/provenance on an already imported product cannot silently be replaced with another source identity.

For matched updates, omitted optional barcode/reward/active/sale-price columns preserve existing values. Supplying an empty barcode clears it; an empty reward column means zero. Updating MRP alone preserves the existing sale price. Source metadata and identity are retained on committed imports. Matching identical existing data is skipped without attaching new provenance to it.

Exports support native XLSX, formula-safe CSV and JSON schema `salon.products.v1`. They include all matching rows, ignoring UI pagination, up to 5,000 rows / 5 MB. Select All products to include archived records. Fields include the screen values plus separate sale price, active state, source identity/metadata, branch and currency. Native CSV escaping is reversed only for this application's own schema. Branch remapping requires an explicit choice; currency mismatch is blocked.

Catalogue imports/exports do not include or change stock balances, lots, purchase documents, invoice history or reward balances. Use the separate stock migration for opening quantities after product masters are mapped. The previously supplied Current Stocks workbook contains stock report fields, not MRP/barcode/reward catalogue data; MRP is not inferred from its sale-price column.

## Persistence and API

Both providers add ProductCatalogue migrations. StockProducts adds nullable MrpMinor, Barcode/NormalizedBarcode, RewardPoints, SourceSystem/SourceRecordId and SourceMetadataJson. Existing sale prices, IDs, lots, quantities, invoice references and history are preserved. Unique filtered indexes protect nonempty normalized barcode and source identity. ProductImportBatches stores file/actor/rows, selection, commit request and count. Composite branch foreign keys and shared branch transactions remain in force.

| Method/path | Behavior |
|---|---|
| GET `/api/products/` | q, active (optional), unit, sort, descending, page, pageSize. Omitted active returns all; UI starts with current products. |
| GET `/api/products/{id}` | Safe profile and packLocked status |
| GET `/api/products/units` | Fixed supported units |
| POST `/api/products/` | Owner ProductInput; new product creates no stock |
| PUT `/api/products/{id}` | Owner; version required |
| POST `/api/products/{id}/delete` or `/restore` | Owner `{version}`; archive/recovery |
| GET `/api/products/export?format=xlsx|csv|json` | Owner, same directory filters, ignores page |
| GET `/api/products/import-template` | Owner native XLSX sample |
| POST `/api/products/imports/preview` | Owner fileName/content/sourceSystem/sheetName/updateMatched/allowBranchRemap; XLSX content base64 |
| POST `/api/products/imports/{id}/commit` | Owner requestId/selectedRows |

ProductInput contains name, mrp, volume, unit, barcode, rewardPoints, optional salePrice, isActive and version. Existing stock product autocomplete and billing routes are retained. Directory reporting supports up to 50,000 branch products; larger installations require batched reports. Review [SQL Server script](schema/products-sqlserver.sql) before deployment; live SQL Server execution remains a deployment check. Local pre-upgrade backup: `App_Data/salon-development.pre-products-backup.db`.

## Verification

Thirteen API tests cover profile lifecycle, uniqueness/precision/stale versions, unknown MRP, locked packs/stock continuity, immutable invoices, atomic/replayed imports, explicit matched updates and stale previews, XLSX/CSV/JSON round trips, full export/filters and branch/role/CSRF boundaries. Seven UI tests cover forms/error retention, edit pack locks, archive recovery, filters/sort/page/export, reviewed selected import and read-only access. Final suite/build/browser evidence is recorded in verification.md.
