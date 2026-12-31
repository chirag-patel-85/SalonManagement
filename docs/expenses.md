# Add & Manage — Expenses

The first Add & Manage menu item is Expenses. Billing changes are deferred. The new screen uses the existing local design system and supports add/edit, date/payment filters, text search, pagination, filtered totals, report exports and previewed imports. All routes/data are branch-scoped and Owner-only, including downloads. Receptionist accounts cannot read or mutate expenses. This role choice can be extended through an agreed permission model later.

## Fields and behavior

- Date, type of expense, amount paid, payment mode, recipient and description are required for new/manual entries. Type accepts new text and suggests existing branch types as you type; it is not a long dropdown.
- Paid by is the signed-in user's display name for new entries. Imports retain the historical payer text, including unknown/blank names. The actual importing/recording user is tracked separately; a payer label never grants application access.
- Amounts are positive, at most 1,000,000,000, with two decimals, stored in integer minor units. Dates support 1900–2100. The branch's two-decimal currency is explicit.
- Default view is today in the branch time zone. Date filters include both endpoints. All dates clears the date/payment/search filters. Search covers type, recipient, payer, description and payment label. Totals cover the complete filtered result, independent of pagination.
- Saves use request IDs, optimistic versions, branch write transactions and audit events. Edit preserves original payer/provenance. Repeated add requests do not create duplicate expenses; stale edits return 409.
- This is an expense register, not an external payment instruction, vendor payable ledger or a second billing collection. No deletion/payment reversal API is added.

## Export

Choose current filters or all expense data in the selected branch. Export includes all matching records, not just the displayed page. Formats:

| Format | Purpose |
|---|---|
| Excel-compatible `.xls` | HTML table, matching the supplied legacy report's actual format; it is not a binary BIFF workbook. Excel may display a format/extension notice. |
| UTF-8 CSV | Quoted fields, multiline descriptions and Unicode. A BOM assists spreadsheet applications. |
| JSON | Versioned `salon.expenses.v1` migration export containing all expense business fields and source metadata. Recommended migration format. |

Columns begin with the legacy Date, Type, Amount, Payment mode, Recipient, Paid by, then add Description, Expense ID, Branch, Currency, source identity/file/row/timestamp metadata, recording IDs, timestamps and schema version. CSV/HTML text that resembles a spreadsheet formula is escaped; the versioned importer restores literal text. JSON preserves literal strings. HTML is encoded rather than executed. Exports are limited to 50,000 rows per request and never silently truncate; use narrower date batches for larger registers. Import limits below are smaller, so export smaller migration batches where needed.

## Import and review

Accepts UTF-8 CSV/TSV (comma, tab or semicolon), this legacy HTML-table `.xls`/`.html` format, and our versioned JSON. Actual binary `.xls` and `.xlsx` workbooks must be saved as CSV first. No scripts, external links, images or workbook formulas are executed/fetched.

Each file is limited to 2 MB / 5,000 rows. Use smaller date batches for larger exports. Source system names must remain consistent across files from the same source. Select Day first, Month first or ISO dates; ISO is always accepted. Currency mismatches are blocked. Branch mismatches are blocked unless the user explicitly enables mapping into the currently selected branch; original source values remain in metadata.

Preview persists parsed rows and shows values, errors, warnings and duplicate status. Only Ready rows are selected by default. The user can deselect rows or explicitly select Possible duplicates when they represent separate real expenses. Invalid/source-conflict rows are blocked. An empty report yields an empty preview, not a fabricated expense. Importing a selection is atomic: if any selected row is invalid/conflicting, no selected rows are saved.

| Source report column | Destination / rule |
|---|---|
| Date | SpentOn, parsed with the selected date convention. |
| Type | Type, required, up to 120 characters. |
| Amount | AmountMinor, strict positive two-decimal amount; common comma grouping and INR labels supported. |
| Payment mode | Historical text retained, up to 40 characters; no conversion to a live payment gateway. |
| Recipient | Recipient, required, up to 120 characters. |
| Paid by | Historical payer text, up to 120 characters. Does not provision or impersonate a user. |
| Description, if present | Description, up to 2,000 characters. Missing source descriptions remain blank with a warning. |
| Source ID / Expense ID, if present | Stable source key, scoped to source system and selected branch. |
| Other columns | Preserved in source metadata with an unmapped-column warning. |

The supplied sample has six headers and a “No result found” placeholder, with no expense records, description column or stable IDs. Its exact empty structure is a test fixture. Populated legacy rows are covered using synthetic fixtures; a populated production export is still needed to validate the real source's value conventions and completeness before production migration.

### Duplicate policy

- Existing source system/ID with matching business content is Already imported and skipped. A changed business record with that source ID is a Conflict; imports do not silently overwrite it.
- Reports without IDs receive a file-content/row key. Re-importing the identical file is safe. Overlapping files with matching business fields are Possible duplicates, requiring review. Identical expenses can be real separate payments, so they are not silently discarded.
- Repeated confirmation of the same preview/selection returns its prior result. Different selections on a committed preview are rejected. Concurrent imports recheck source keys under a database transaction.
- Only the user who created the preview can commit it; uncommitted previews expire after 24 hours. Import batches retain filename/fingerprint, selected rows, actor, completion time and counts. No raw HTML is rendered or used as application instructions.

## API

All mutations require the existing CSRF token; all routes require Owner and an assigned active branch.

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/expenses?from=&to=&type=&paymentMode=&q=&page=&pageSize=` | Paged register and totalAmount over all matches. Page size 1–100, default 25. |
| GET | `/api/expenses/{id}` | Branch expense detail/version. |
| POST | `/api/expenses` | Add `{spentOn,type,amount,paymentMode,recipient,description,requestId}`. |
| PUT | `/api/expenses/{id}` | Edit the same payload with original requestId and current version. |
| GET | `/api/expenses/types?q=` | At most 20 existing type suggestions; new types remain free text. |
| GET | `/api/expenses/export?format=xls|csv|json` | Download; same business filters as the register, pagination intentionally ignored. Omitting filters exports all branch expense data within the stated limit. |
| POST | `/api/expenses/imports/preview` | `{fileName,content,sourceSystem,dateFormat,allowBranchRemap}` → previewId, warnings, row values/errors/statuses. |
| POST | `/api/expenses/imports/{previewId}/commit` | `{requestId,selectedRows:[2,3]}` → imported/skipped/alreadyCommitted counts. Row numbers are logical data positions starting after the header. |

## Storage and verification

`Expenses` adds business data, source keys/metadata, request/version tokens and import linkage. `ExpenseImportBatches` retains previews/commit history. Composite branch foreign keys and unique branch request/source indexes prevent cross-branch links and replay duplicates. No Identity accounts or permissions are imported from payer text.

SQL Server and SQLite each add ExpensesAndImport migrations. The existing development database was backed up before applying them. Production migration remains explicit; review [expenses-sqlserver.sql](schema/expenses-sqlserver.sql). SQL Server scripts/models were generated/checked, not executed against a live SQL Server.

The regression suite includes 67 backend and 44 frontend tests. Expense tests cover the exact supplied empty file, populated HTML, CSV/JSON round trips, Unicode/formula-like literals, source metadata, missing descriptions, dates/currency/branch mapping, validation, atomicity, retries, overlaps and concurrent imports. UI tests cover menu navigation, add/edit conflicts, filtering/export scope, preview selection and empty files. See verification.md for live checks.
