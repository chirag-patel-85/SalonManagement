# Workspace verification

Verified locally on 30 December 2026 using .NET SDK 11.0.101, Node 24.24.0, React 19.3.1 and Vite 8.4.6.

## Automated results

| Check | Result |
|---|---|
| Backend Release build and integration suite | **67 passed**, 0 failed: 13 foundation, 12 operational, 15 billing, 11 expense, 10 service-management and 6 package tests. |
| Frontend Vitest / Testing Library suite | **44 passed**, 0 failed: 6 foundation/navigation, 10 operational, 6 billing, 5 autocomplete, 6 expense, 6 service-management and 5 package tests. |
| Vite production build | Passed; local CSS/JS assets emitted. |
| .NET Release publish with built frontend | Passed; output in ignored `artifacts/publish`. |
| SQL Server migration generation | Billing, expense, service and package migrations with idempotent SQL Server scripts generated. |
| EF pending-model checks | No pending model changes for SQL Server or SQLite. |
| Reference-site dependency scan | No original-site domain, image path or supplied reference password found in application sources. |

Backend tests use isolated SQLite databases and real HTTP/Identity middleware. Foundation coverage includes CSRF, login/lockout, selection requirements, assigned branch checks, session expiration/revocation, logout replay, disabled users and security stamps. Operational coverage includes persisted master/client records, branch isolation and role permissions, validation and stale versions, enquiry conversion/history, calendar UTC boundaries, provider/client overlap, adjacent bookings, cancellation, simultaneous reservation requests, working hours, lifecycle restrictions, idempotent requests, immutable service snapshots, pending rescheduling and preservation after rejected edits. A Phase 1 database migration test checks preserved branch data.

Frontend tests cover login/branch/session flows, planned-module labels, client create/edit, service/category and staff forms, stale errors, enquiry conversion/book shortcut, booking availability and offset conversion, calendar views/provider filtering, role restrictions, shortcut cleanup and DST conversion.

Billing coverage adds authoritative discount/tax/rounding, immutable issue snapshots, split/partial collections, unused advance credit, allocation and receipt idempotency, conflicting/stale requests, cross-branch/client rejection, CSRF/correction permissions, concurrent collections and competing credit allocations, void/reversal history, overdue balances, appointment billing uniqueness, Unicode receipt notes and an additive Phase 2 database upgrade. Frontend billing tests cover draft-review-issue-payment, advances/allocation, server-error input preservation, filters/print action and correction permissions.

## Phase 3 live browser checks

- Built frontend served by the Release .NET backend in Development; owner login and Central branch selection succeeded.
- Saved/reviewed/issued an invoice: service 650, discount 10% = 65, exclusive tax 18% = 105.30, final 690.30.
- Recorded a 200 cash payment, leaving 490.30 due, then a 600 UPI-labelled synthetic advance with a reference.
- Applied 490.30 advance credit: invoice became Paid, outstanding became zero, unused credit remained 109.70. Reload preserved the records and totals.
- Advances view showed the receipt and remaining 109.70. No console errors observed during these checks.
- Desktop visual inspection and phone 375 x 812 / tablet 768 x 1024 checks: no page-level horizontal overflow. Invoice tables scroll within their named region; the mobile dialog fits the viewport. Overrides reset afterward.
- Local print CSS and the print action are supplied; the action is covered in UI tests. A full browser PDF pagination/export acceptance test has not been performed.

## Retained Phase 1/2 live browser checks

- Built frontend served directly by .NET: owner login and Central branch selection.
- Created a synthetic enquiry, converted it to a client, opened the client booking shortcut, selected a service/provider, checked availability and saved the booking.
- Reload confirmed persistence. Rescheduled the booking from 16:00 to 17:00; week and month calendars showed the saved client/provider/service/time and estimate.
- Service and staff/provider screens displayed their persisted records; no console errors observed during the final screen checks.
- Mobile at 375 × 812 and tablet at 768 × 1024: no horizontal page overflow observed. Calendar uses its own horizontal scroll region; day view provides provider cards. Temporary viewport overrides were reset.
- Phase 1 checks retained: receptionist sees only its assigned branch; branch switching/reload restoration/logout work; mobile navigation opens/closes and hides closed links from the accessibility tree.
- Built assets work under the backend Content Security Policy. Runtime application assets and requests remain local/same-origin.

The user-requested UI UX Pro Max search workflow informed the shell, tables, feedback, keyboard focus, dialog focus handling and responsive controls. The generated master and implemented local-font palette override are recorded under `design-system/salon-workspace`. Visual checks do not constitute a complete assistive-technology accessibility audit.

## Limits and deployment verification

- SQL Server migrations were **generated and model-checked, not applied to a live SQL Server**. A configured server is required to validate migrations and provider-specific concurrency before deployment. SQLite tests do not prove SQL Server execution behavior.
- The Release backend was run in **Development**, using local synthetic fixtures. Production HTTPS, proxy settings, secrets, Data Protection key persistence and initial-owner provisioning remain deployment tasks.
- The local Phase 2 database was backed up before its additive Phase 3 migration. Take a separate backup before migrating another database.
- CI configuration exists, but no remote GitHub Actions run was triggered. Changes remain local and uncommitted; nothing was pushed or deployed externally.
- Product/package/member billing, coupons, credit notes, actual gateway payments/refunds, automated delivery, stock, payroll, reports, public booking and user/branch administration remain future scope. See the functionality matrix for partial and planned functionality.

## Billing autocomplete update

Autocomplete tests cover server search beyond the initial suggestions, keyboard selection, invalidation after editing, locked selections, stale-response handling, network errors and Escape. Billing workflow tests now select client/service/invoice suggestions through their comboboxes and verify the submitted record IDs. Client/service/invoice collections use autocomplete; short fixed sets retain dropdowns, as requested.

Live browser verification confirmed name search and keyboard client selection, service suggestions with code/price, mouse selection of a service, and cancellation without saving. No browser console errors were observed.

## Expenses automated verification

Verified additive provider migrations and regression coverage for expense create/edit/stale versions, filters/totals, owner/branch/CSRF permissions, the exact supplied header-only HTML .xls, populated synthetic HTML, CSV/JSON/HTML round trips, Unicode and escaped formula-like values, source metadata, validation/atomic selection, missing descriptions, date conventions, branch/currency mapping, replay protection, source conflicts, possible duplicates and simultaneous imports. Frontend checks cover Add & Manage navigation, add/edit, explicit export scope, preview selection and empty reports. See expenses.md for format limits and the remaining need for populated real-source migration validation.

### Expenses live browser verification

- Owner opened Add & Manage / Expenses on the built local frontend, saved a synthetic 125.50 expense and saw the exact filtered total.
- The supplied HTML .xls produced Review 0 rows with missing-description/empty-report warnings and a disabled import button.
- A populated synthetic CSV previewed one Ready row; confirming imported 25.50 with its original historical payer. The total became 151.00.
- Payment-mode filtering returned the expected empty view; All dates restored both records. Reload preserved both records and the total.
- Downloaded the all-branch JSON export and inspected its schema, two records and 151.00 total. Re-uploading that download marked both rows Already imported and selected zero rows.
- Desktop, 375 x 812 phone and 768 x 1024 tablet checks showed no page-level horizontal overflow. The phone import dialog fit within the viewport. Temporary overrides were reset. No browser console errors observed.
- Release publish succeeded. SQL Server remains generated/model-checked rather than live-server tested. Current changes remain local and uncommitted.

## Services automated verification

Service coverage adds native XLSX read/write and Open XML schema validation, source-compatible cells without references, seven-column mapping, repeated names, 0/1/3-minute services, numeric sorting/paging, category creation/search/rename/delete constraints, recovery, stale versions, branch/role permissions, CSV/XLSX/JSON round trips, literal formula/apostrophe text, four-decimal prices, unused categories and atomic selected-row import. Frontend checks add the service form/category autocomplete, category modal actions, delete/restore, export scope, native-file upload preview and readonly access. SQL Server and SQLite snapshots were model-checked; the SQL Server script is generated rather than applied to a live server.

### Services live browser verification

- Owner login and Central Studio selection succeeded against the built frontend served by the Release backend in Development. The additive SQLite migration applied successfully after a database backup.
- Add & Manage showed Expenses followed by Services. The service form uses category autocomplete; View category opened the searchable category-management modal.
- The supplied Grooming Lounge.xlsx preview accepted all 472 services and identified 47 new categories, with Hair already present. All 472 rows were selected as ready. The real workbook was previewed only; its records were not committed.
- A separate synthetic CSV imported one service and one category. Reload retained its one-minute duration, price 10.25, membership price 9.00, two reward points and source code.
- Exporting all branch services downloaded a native Services_CENTRAL.xlsx workbook. Automated tests cover its Open XML validity and import round trips.
- The narrow viewport displayed stacked controls and a scrollable category modal. This check does not constitute a complete accessibility audit. Temporary viewport overrides were reset.
- Implementation files are present in local commit cb3a50a. Final documentation updates remain uncommitted. No push or external deployment was performed by this agent; live SQL Server verification remains outstanding.

## Packages verification

- Six API integration tests cover multiple-service creation, persisted decimal calculations, row replacement on edit, stale versions, reversible deletion, snapshot retention, restore dependencies, branch isolation, Owner/reception roles, CSRF, invalid/duplicate inputs, date filters, numeric sorting/paging and zero/negative savings. Five UI tests cover service/category autocomplete payloads and totals, add/remove rows, conflict preservation, delete/restore and readonly detail/filter access. Navigation coverage verifies Packages routing and aria-current without affecting Expenses.
- The complete suite passed: 67 backend tests and 44 frontend tests. The final App navigation check passed after correcting its active-state expression. Production Vite build and Release publish passed. Both provider snapshots report no pending model changes.
- Backed up the local SQLite database to App_Data/salon-development.pre-packages-backup.db before successfully applying PackageCatalogue. Generated schema/packages-sqlserver.sql; a live SQL Server migration has not been executed.
- In the local Development app, Packages appeared after Services under Add & Manage. Autocomplete selected Signature haircut at 650 with quantity 2 and Blow dry at 450 with quantity 1. Saving produced worth 1,750, package price 1,500, savings 250 and 14.29%. Reload retained both rows and values.
- Edit loaded the retained selections and quantities. Changing price to 1,400 saved; View showed both rows, worth 1,750, savings 350 and 20.00%.
- Desktop layout was visually reviewed. At phone 375 × 812 and tablet 768 × 1024, no page-level horizontal overflow was measured. Phone edit fields stacked and the dialog scrolled within the viewport. Temporary overrides were reset. No browser console errors were observed. This is not a full assistive-technology audit.
- Package work remains local and uncommitted, with no push or external deployment by this agent. Existing user changes/commits were retained. Source-file migration, sales, client entitlement/redemption and package billing are explicitly later scope; see packages.md.
