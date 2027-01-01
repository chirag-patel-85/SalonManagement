# Vendors

Products → Vendors manages the branch supplier directory with the screenshot fields: required vendor name/contact and optional email, address, GST number and company details. Owner access and selected-branch authorization apply to every endpoint. All assets remain local.

## Directory and purchases

Add and versioned edit persist every field. Search covers name, formatted/normalized contact, email, address, GST and company details. Column sorting, current/archived/all filters and 10/25/50/100-row pagination are available. Export includes all matching records across pages.

Delete archives the profile after confirmation. Purchases, stock and history remain intact, the contact stays reserved, and Restore makes it selectable again. Contacts accept 7–15 digits after formatting is removed; names are not unique. A conflicting contact produces a validation message, including when archived.

View profile displays company/contact details, currency-separated totals calculated from actual posted purchase receipts, and a searchable/paged purchase history. View purchase opens the exact receipt in Add Stock. Add stock for this vendor prefills the vendor autocomplete, contact and GST. Saved purchase receipts link back to the profile. The directory uses the existing ProductVendor IDs, including suppliers created during earlier Add Stock purchases.

Editing a vendor changes future selections; posted purchase names, contacts, GST, amounts and stock history remain as recorded. Archived vendors cannot be selected for new purchases. A stale vendor version requires reviewing the purchase again.

Due, credit and net totals summarize immutable receipt amounts. They do not represent a later-payment ledger or automatically allocate credit. Purchase returns/corrections, later supplier payments, credit allocation and historical purchase-document import/export remain separate work.

## Export and reviewed import

Download XLSX, CSV or versioned JSON (`salon.vendors.v1`). Native exports retain all profile fields, active state, branch and source identity/metadata. Contacts and formula-like text are exported as literal values. Select All vendors before export to include archived profiles. A sample XLSX with the six screenshot fields is available in the import dialog.

Imports accept XLSX, CSV/TSV or native JSON, up to 5 MB and 5,000 rows. XLSX formulas/macros are rejected. Header aliases include Vendor name/Name/Product vendor name and Contact number/Contact/Phone/Phone number. Unknown source columns are retained as metadata. Missing optional columns preserve matched values; explicit blank optional columns clear them. Preview shows the effective values to be saved.

Matching uses source system/ID first, then normalized contact within the branch. A missing source ID is derived from contact. Unchanged records are AlreadyImported; changed matches require Allow updates to matched vendors. Invalid rows and conflicts cannot be selected. A matching name with a different contact is PossibleDuplicate and requires manual selection rather than automatic merging. Native exports from another branch require explicit remapping.

Preview creates no vendor or transaction. Review row statuses, select rows and confirm. Commit rechecks versions under the branch write lock and writes the selected set atomically. Retry uses the same request/selection, preventing duplicates; stale previews or changed selections are rejected. Previews expire after 24 hours and only their creator may commit them. Profile imports never manufacture purchases, stock, payments or balances.

No real vendor workbook was supplied for this increment. The native sample and screenshot-header adapter are tested with synthetic data; reconcile a populated source export in staging before cutover. Import vendors before historical purchase documents when that later adapter is delivered.

## API and persistence

| Endpoint | Behavior |
|---|---|
| GET `/api/vendors/?q=&active=&sort=&descending=&page=&pageSize=` | Search, filter, sort and page directory; omit active for all |
| POST `/api/vendors/` | Add profile |
| GET/PUT `/api/vendors/{id}` | Read or versioned edit |
| POST `/api/vendors/{id}/delete` or `/restore` | Versioned archive/recovery |
| GET `/api/vendors/{id}/profile` | Profile and receipt totals by currency |
| GET `/api/vendors/{id}/purchases?q=&page=&pageSize=` | Linked purchase register |
| GET `/api/vendors/export?format=xlsx` | All matching profiles; CSV/JSON also supported |
| GET `/api/vendors/import-template` | Sample XLSX |
| POST `/api/vendors/imports/preview` | Validate/review file |
| POST `/api/vendors/imports/{id}/commit` | Atomic selected-row commit |

ProductVendors gains Email (254), Address (1,000), CompanyDetails (4,000), SourceSystem (80), SourceRecordId (200) and SourceMetadataJson. Existing Name/Phone/GST, IDs, versions and purchase foreign keys remain shared. Normalized contact and nonnull source identity are unique within each branch. VendorImportBatches retains actor, versioned preview, chosen rows, request identity and commit timestamp/count. Both SQL Server and SQLite have additive VendorDirectory migrations; see [SQL Server deployment script](schema/vendors-sqlserver.sql).

Back up before upgrading an existing database. The local backup is `App_Data/salon-development.pre-vendors-backup.db`. Production startup does not apply migrations. Live SQL Server execution remains a deployment check; [verification](verification.md) records the checks performed here.
