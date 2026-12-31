# Add & Manage — Services

Services is the second item after Expenses under Add & Manage. It extends the existing service/category records used by appointments and billing; it does not introduce a second catalogue. Billing revisions remain deferred. All application assets, SVG icons and fonts are local.

## Delivered functionality

- Inline add form: service name, searchable category, duration, price exclusive of tax, membership price, reward points, audience (Men & Women / Men / Women), website visibility and a unique editable service code. A code is provided automatically because the supplied legacy export has no code column.
- Edit, recoverable delete, restore, active/deleted/all views, name/code/category search, category/audience filters, 10/25/50/100-row pagination and sortable name/audience/category/duration/price/member-price/reward columns.
- View category opens a modal with search, sorting and pagination. Owner can add/rename/delete/restore categories. A category with active services cannot be deleted; move/delete those services first.
- Delete removes a record from the active catalogue rather than erasing it. Existing appointment/invoice snapshots remain intact. Restore is available from the deleted view; a service's category must be active before service restoration.
- Assigned receptionists can browse services/categories. Owner is required for catalogue mutations, imports and exports; branch assignment, session and CSRF checks remain authoritative.

Category selection and filtering use server-searched autocomplete, following the user's large-list preference. Audience, status, export format and page size have few fixed values and use dropdowns.

## Duration and price rules

The supplied workbook contains durations below the previous five-minute minimum, including zero-minute entries. The catalogue now preserves whole durations from **0–480 minutes**. Zero-minute services may be billed but cannot be scheduled until a positive duration is entered; the appointment API explicitly rejects them. No duration is silently rounded or replaced during import.

Prices support 0–1,000,000 with up to four decimal places, matching the existing catalogue storage. Membership prices have the same rule. Reward points are whole numbers from 0–1,000,000. Billing still applies its documented two-decimal amount rules; member/reward fields remain catalogue metadata until their business phases are implemented.

## Source workbook mapping

Read-only inspection of the supplied workbook found one worksheet (`Sheet1`), **472 service rows**, seven columns, **48 distinct category labels**, repeated service names and five zero-minute rows. No formulas were present. The workbook is not copied into tracked fixtures or committed as application seed data.

| Source column | Destination |
|---|---|
| Name | Service name; names need not be unique. |
| Service for | Men & Women maps to Everyone; Men and Women retain their meanings. |
| Category | Required category name, matched case-insensitively to the current branch; missing categories are created only for selected imported rows. |
| Duration | Whole minutes; accepts a number or a value such as `10 Min`. Zero is preserved with a scheduling warning. |
| Price | Regular price, exclusive of tax. |
| Membership price | Membership price; retained separately. |
| Reward point | Whole reward points. |

The source file does not provide service codes, stable IDs or website visibility. Import generates stable-per-file/row codes and preserves original column values as metadata. Visibility defaults to visible and is flagged for review. Repeated names across categories or differing variants are not collapsed. Original garbled/spelled labels are not silently rewritten.

## Import and export

Native **XLSX**, UTF-8 CSV/TSV, versioned JSON and legacy HTML-table XLS are supported. Binary BIFF XLS is not supported. Native workbook I/O uses the pinned [Open XML SDK](https://www.nuget.org/packages/DocumentFormat.OpenXml/3.5.1), inside the .NET application; it does not invoke Excel, execute formulas/macros or fetch external workbook links. Formula/error cells are rejected with a clear message. Workbooks are bounded to 5 MB compressed, 20 MB expanded, 200 ZIP entries and 5,000 records. Multi-sheet files require a worksheet name unless a Services sheet is identifiable.

Export includes all filtered services, independent of displayed pagination, or all branch services when All is selected. XLSX/CSV begin with the source's seven columns, then include code, visibility, active/category state, source identity, branch/currency and metadata. Real XLSX exports use literal string cells and numeric price/reward cells. CSV escapes spreadsheet-formula-like text while retaining round-trip literals. JSON preserves all service business fields and includes unused categories; those appear as category-only import rows when needed. Export is bounded to 5,000 services / 5 MB; excessive requests fail explicitly rather than truncating.

Preview shows every row's values/status/warnings, new categories and a selection. Ready records are selected by default. Invalid/conflicting records are blocked, existing matching source IDs are Already imported, and possible duplicates require explicit review/selection. Missing stable IDs mean an overlapping changed export cannot safely be treated as an automatic update. Imports never silently overwrite prices or existing records.

Confirmation is atomic under the branch database lock. Source keys and codes are checked again before saving. Re-confirming the same preview/selection is safe; different selections on a committed preview are rejected. Only the previewing user may commit, and uncommitted previews expire after 24 hours. New categories, imported services and import audit history commit together. Currency mismatches are blocked. Branch mismatches require explicit mapping to the selected authorized branch.

## API additions

| Method | Route | Behavior |
|---|---|---|
| GET | `/api/operations/services` | Existing read route extended with categoryId, audience, sort and descending; retains q, active, page and pageSize. |
| GET | `/api/operations/categories/search` | Paged searchable active/deleted categories, name sorting and active-service counts. Existing `/categories` array route is retained for compatibility. |
| GET | `/api/operations/categories/{id}` | Branch category detail for selected autocomplete values. |
| POST | `/api/operations/services/{id}/delete` or `/restore` | Owner `{version}`; reversible active-state change with stale-version checks. |
| POST | `/api/operations/categories/{id}/delete` or `/restore` | Owner `{version}`; category dependency rule enforced. |
| GET | `/api/operations/services/export?format=xlsx|csv|json` | Owner download, same business filters; pagination ignored. |
| POST | `/api/operations/services/imports/preview` | Owner `{fileName,content,sourceSystem,sheetName?,allowBranchRemap}`. XLSX content is base64; text formats are UTF-8 text. |
| POST | `/api/operations/services/imports/{previewId}/commit` | Owner `{requestId,selectedRows}` → imported/category-created/skipped counts. |

Service/category create and update retain their existing endpoints. Manual service creation assigns workspace source identity. Imports retain source-system/ID and metadata; categories are matched by normalized names. `ServiceImportBatches` records preview values, actor, file, selection and completion. Composite branch foreign keys and unique source/code indexes protect relationships and repeated imports.

## Verification and rollout

The current suite has 67 backend and 44 frontend tests. New coverage includes native inline-string XLSX without cell references (matching the source layout), schema-valid XLSX export, CSV/JSON round trips, literal formula/apostrophe text, four-decimal prices, repeated names, short/zero durations, unused categories, deletion/restore, category dependencies, stale versions, permissions, branch mapping and atomic import. See verification.md for live browser evidence.

Both providers add `ServiceManagementImport` migrations. The local development database was backed up first. Review [services-sqlserver.sql](schema/services-sqlserver.sql) before deployment; SQL Server migration execution and concurrency remain to be checked on a configured live server. The import does not create production users or grant permissions. Source-file data is not automatically committed into a branch by implementing its importer.
