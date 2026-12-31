# Clients directory and migration

The Clients menu now uses a dedicated React workspace backed by the existing Client records and branch-scoped APIs. It preserves booking, enquiry conversion, billing autocomplete and client-history links. All assets stay local; the original site's URLs, images and client records are not embedded in application code or test fixtures.

## Functionality

- Four segmentation cards show current branch records, Active, Churn prediction and Defected. The user confirmed **60 / 120 days**: last visit within 60 days is Active; 61–120 is Churn; over 120 is Defected. Never visited is a separate count/filter, not automatically classed as Defected. Archiving is independent of visit recency. Cards show branch totals, not the current table's filtered count.
- Filters: client reference/legacy ID, name, contact, email, source, assigned employee, service and gender. Filter applies the form; Clear resets it. Global search also matches invite codes. Source, employee and service use server autocomplete; short status/gender/page-size sets use dropdowns.
- Sortable/paged table: selection, displayed ID, name/contact, revealable invite code, first/last visit, last service/provider, last bill, gender, source points and profile/archive/WhatsApp actions. Native numeric bill/point sorting and natural numeric legacy-ID ordering are supported. Page sizes are 10/25/50/100.
- Add/edit modal: name/contact, birth date, anniversary, gender, email, source, address, assignment and notes. Empty source defaults to Walk-in; gender defaults to Unspecified. Manual contacts retain the existing 7–15 digit/formatted-phone rule. Name/contact are required; phone uniqueness is branch-wide and includes archived records.
- Profile: contact/demographic/source/assignment data, summaries, invite reveal, edit, recent appointments/enquiries and booking/billing shortcuts. History sections retain the existing 100-record cap.
- Owner-only recoverable archive/restore. History stays linked, and future pending/checked-in appointments prevent archival through either the dedicated action or ordinary update API. Assigned operational staff can edit profiles, including archived profiles, without changing archive state. Unchanged inactive assignments can be retained; new assignments must be active and in the same branch.
- WhatsApp opens only a user-reviewed draft link after an explicit international number is supplied. The application does not infer a country code, contact WhatsApp on page load, or send messages. Live verification does not open the external link.

## Summary provenance

First/last visit use completed appointments and issued walk-in invoices, combined with retained source dates. Pending/cancelled appointments and draft/voided invoices do not establish visits. An issued invoice linked to an appointment is not treated as a separate walk-in visit. Last-service/provider labels come from the most recent dated local visit when it is at least as recent as the source's date; otherwise source labels remain. Last bill uses the latest issued invoice when its date is at least as recent as the source last-visit date. This is a displayed summary, not a recreated historical transaction.

Service filtering uses real local service IDs in completed appointments or issued walk-in invoice lines. Imported comma-separated service/provider labels are not guessed into local IDs or employee assignments. Source points remain an informational snapshot and do not create a spendable loyalty balance. The client file does not contain a points ledger, invoices, payments, visits or message consent.

## Supplied workbook mapping

`Grooming Lounge (1).xlsx` is a native XLSX with one Sheet1, one header and **10 client records**. Its first column is unnamed and entirely blank, so it can be ignored safely. All contacts are 10 digits and unique; IDs are unique; no formulas were found. The report uses day-first visit dates and includes no email, address, birth/anniversary, source or assignment fields. It is a page-sized report rather than evidence of a complete 3,690-client export.

| Source column | Destination |
|---|---|
| Id | Source system/record identity; displayed legacy reference |
| Name | Client name |
| Contact number | Original formatted contact + normalized unique contact |
| Your Invite Code | Retained invite code |
| First visit / Last visit | Imported date-only snapshots |
| Last service / Last service provider | Original text snapshots; no inferred local relationships |
| Last bill amount | Decimal source snapshot, not an invoice or receivable |
| Gender | Validated gender |
| Points | Nonnegative source points snapshot |

Missing contact/demographic values remain empty/null, assignment remains unassigned, and source defaults to Legacy import. Original columns and unknown fields are retained in source metadata. No actual source rows are copied into tracked tests or source files. The real workbook is previewed only, not committed automatically.

## Import and export

Owner can download a header-only XLSX sample matching the add-client fields. Imports support native XLSX, CSV/TSV and the application's versioned JSON. Legacy phone rule defaults to 10 digits, with an explicit 7–15 digit international option. Canonical backups retain the application's existing phone rule. ISO and day-first dates are supported. Styled Excel date cells respect the 1900/1904 date system; the fictitious 1900-02-29 is rejected. Formulas/macros and unsupported formats are rejected; values are never executed.

Preview persists validated rows and shows missing-field/page-size warnings, IDs, contacts, visit/bill/points snapshots and per-row errors. Ready rows are selected; same-name/different-contact candidates require explicit duplicate review. Existing contacts, invite/client-code collisions and changed stable source IDs are blocked rather than overwritten. Matching source records are Already imported. Duplicate contacts/identities within the file are invalid. Invalid selections roll back the whole commit. Commit rechecks relationships/conflicts under the shared branch lock, records actor/batch/request/selection and supports safe replay. Previews expire after 24 hours and only their previewing user may commit them.

Different source branches require explicit remapping; currency mismatches are blocked. Unknown/inactive assignment IDs are blocked unless the user explicitly chooses import-unassigned, in which case the original assignment is retained in metadata. Names are not matched into employee access or assignments automatically.

Export supports native XLSX, formula-safe versioned CSV and full-profile JSON. Scope is explicit: all matching filters, all branch clients including archived, or up to 500 selected clients. It ignores UI pagination, validates selected-branch IDs and limits output to 5,000 rows / 5 MB rather than silently truncating. Client exports include implemented profile fields, original source snapshots, identity and metadata. Native transaction history is a separate module migration; derived report columns do not manufacture local transactions on import. JSON/XLSX cells retain literal formula-like text; versioned CSV escaping is reversed only for this application's own schema.

## Schema and API

Client adds a unique local reference and invite code, optional assigned Employee relationship, source system/ID/metadata/batch and imported summary fields. `ClientImportBatches` stores validation, selection, request and completion audit information. Same-branch composite foreign keys and unique phone/code/source indexes protect persistence. Basic client DTOs deliberately exclude navigation objects so assignment cannot leak private employee salary/account details or import batch contents.

| Route | Behavior |
|---|---|
| GET `/api/operations/clients` | Existing lightweight lookup remains compatible. `includeSummary=true` adds the directory read model and filters q/active/clientId/name/phone/email/source/assignedEmployeeId/serviceId/gender/segment/asOf/sort/descending/page/pageSize. |
| GET `/clients/segments` | Branch current-record counts and agreed thresholds, optional asOf date |
| GET `/clients/{id}/profile` | Derived summaries and safe profile DTO |
| POST/PUT `/clients` and `/clients/{id}` | Existing profile APIs extended with assignedEmployeeId; version required for updates |
| POST `/clients/{id}/delete` or `/restore` | Owner `{version}`, recoverable state change |
| GET `/client-sources?q=...` and `/client-sources/{key}` | Growing source autocomplete, including the reference source vocabulary and existing custom values |
| GET `/clients/export?format=xlsx|csv|json` | Owner export with directory filters or selectedIds |
| GET `/clients/import-template` | Owner native XLSX sample |
| POST `/clients/imports/preview` | Owner fileName/content/sourceSystem/sheetName/phoneRule/allowBranchRemap/allowUnmappedAssignments; XLSX content is base64 |
| POST `/clients/imports/{previewId}/commit` | Owner requestId/selectedRows |

All abbreviated routes above are under `/api/operations`. Existing detail/history routes and client-ID booking/billing links remain. Summary endpoints currently support up to 50,000 branch clients; larger installations need a batched/materialized reporting implementation. Lightweight booking/billing autocomplete does not build the full summary read model.

Both providers add `ClientDirectory` and `ClientIdentityDefaults`. The latter backfills references/invites from existing client GUIDs without changing relationships or profile data; filtered indexes permit transitional blank values; application writes always allocate codes. New application clients and imports always receive codes. Local DB backup: `App_Data/salon-development.pre-clients-backup.db`. Review `schema/clients-sqlserver.sql` before production; SQL Server migration execution/concurrency remains untested on a live server.

## Verification

Automated tests cover source-compatible no-cell-reference XLSX/blank checkbox columns, snapshots without fabricated transactions, exact recency boundaries, filters/assignment/sorts, selected and full export, literal-text XLSX/CSV/JSON round trips, duplicate/conflict/atomic import/replay behavior, mapping choices, Owner/reception/branch protections, archive booking constraints, completed-visit and issued/void walk-in summaries, legacy upgrades, date systems and formula rejection. UI tests cover forms/autocomplete, filters/cards, profile/edit errors, invite reveal/selection/export, import review, archive/recovery, WhatsApp draft preparation and permissions. Final live evidence and suite totals are recorded in verification.md.
