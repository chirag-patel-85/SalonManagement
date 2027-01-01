# Workspace verification

Verified locally on 1 January 2027 using .NET SDK 11.0.101, Node 24.24.0, React 19.3.1 and Vite 8.4.6.

## Automated results

| Check | Result |
|---|---|
| Backend Release build and integration suite | **176 passed**, 0 failed: 13 foundation, 12 operational, 15 billing, 11 expense, 10 service-management, 6 package, 13 administration, 14 client-directory, 12 stock, 13 product-catalogue, 11 purchase, 11 vendor, 15 consumption, 11 daily-report and 9 day-summary tests. |
| Frontend Vitest / Testing Library suite | **119 passed**, 0 failed: 6 foundation/navigation, 10 operational, 9 billing, 5 autocomplete, 6 expense, 6 service-management, 5 package, 10 administration, 9 client-directory, 7 stock, 7 product-catalogue, 8 purchase, 8 vendor, 9 consumption, 7 daily-report and 7 day-summary tests. |
| Vite production build | Passed; local CSS/JS assets emitted. |
| .NET Release publish with built frontend | Passed; output in ignored `artifacts/publish`. |
| SQL Server migration generation | Billing, expense, service, package, administration, client, stock, product, vendor-purchase, vendor-directory and consumption migrations with idempotent SQL Server scripts generated. |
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

## Administration delivery verification — 31 December 2026

- Added 13 integration tests and 10 UI tests. The complete suite passed: 80 backend and 54 frontend tests. Provider JSON/XLSX export was additionally verified in the focused private-profile test. Vite production build and Release publish passed. Both EF provider models report no pending changes, and schema/management-sqlserver.sql was regenerated after the upgrade correction.
- Integration coverage includes coupon/membership full-field CRUD/validation/stale versions, reminder templates/active state/due dates from completed visits, salary snapshots/idempotency/conflicting retries/filter totals/recovery/exports, independent settings versions, holiday/working-hour booking constraints, assigned branch profiles/logos, Owner-only provider metadata/documents/commissions, branch isolation and schedule-only provider accounts with disabled-profile login rejection. UI coverage includes autocomplete payloads, edit-error preservation, active/inactive transitions, salary export scope, provider profile/commission/account/file flows, independent settings/holiday saves, branch editing and the provider portal.
- The existing SQLite database was backed up to App_Data/salon-development.pre-management-backup.db. Live verification detected blank salon labels and 00:00–00:00 hours from old-row column defaults; ManagementBranchDefaults and corrected initial defaults fixed the upgrade. The new upgrade test and strengthened legacy Phase 1 upgrade test passed. Restart applied the correction; both local branches then showed Salon Workspace and 08:00–20:00.
- Owner login and Central Studio selection succeeded. Add & Manage showed all seven new menus after existing Expenses, Services and Packages.
- Saved synthetic coupon LOCAL10 (10%, cap 100, valid through 2035-12-31), membership Local Silver (price 1,000) and a 30-day Blow dry reminder with supported placeholders. Each appeared in its management table.
- Selected Sam Rivera through salary autocomplete, saved a synthetic 20,000.50 salary record with a comment and saw the exact full-filter total. Native Salaries.xlsx downloaded successfully.
- Provider Documents accepted the ignored synthetic local PNG using the real file chooser and Save photo action. The protected local photo appeared in the provider row, and a download action appeared in the dialog. Browser upload success complements the jsdom file-upload test, which dispatches submit explicitly because native required-file validity is unreliable in that environment.
- Branches displayed only assigned local branches and the selected status. Software settings saved Birthday preference separately from the 20-points-to-1-price conversion. Reload retained both while the master delivery switch remained off. No external messages, money transfers or real user accounts were created in the live browser checks; provider account creation/isolation was tested only in disposable integration databases.
- Desktop settings were visually reviewed; phone 375 × 812 showed stacked settings/provider controls, and tablet 768 × 1024 stayed within page width. Measured document widths were within the viewport. Named tables retain internal scrolling. No browser console errors observed during final checks; temporary viewport overrides reset. This is not a full assistive-technology audit.
- SQL Server migration execution/concurrency, production storage/retention, benefit redemption/ledger integration, earned commissions/payroll, messaging scheduler/transport and source import adapters remain explicitly outside the delivered configuration/register scope. See add-and-manage.md. Work remains local and uncommitted; no push/deployment was performed by this agent.

## Clients live and migration checks

- Release frontend/backend served locally. Owner Clients directory loaded existing branch data after the backed-up SQLite database upgraded through ClientDirectory and ClientIdentityDefaults.
- Created a synthetic client through the modal; reload retained it and the profile displayed Never visited, source and booking/billing links.
- Supplied `Grooming Lounge (1).xlsx` previewed 10 rows, all Ready, with source dates, IDs, invite codes, amounts and points. The preview was cancelled; none of those real client rows were committed. The report is a partial export compared with the screenshot total and requires source reconciliation.
- Imported one synthetic CSV record through preview and selected-row commit. Reload retained it. Synthetic fixtures remain in the local Development database only.
- Phone 375 x 812 and tablet 768 x 1024 had no page-level horizontal overflow. Viewport overrides reset. No browser console errors observed.
- Full automated suites passed 94 backend / 63 frontend tests. A subsequent focused permission regression also passed after permitting profile-only edits of archived clients and retention of an unchanged inactive assignment. Production Vite build, Release publish and both EF model checks passed; idempotent SQL Server script generated.
- SQL Server execution/concurrency remains a deployment check. Client imports retain source summaries without creating visit, invoice, points-ledger or messaging-consent records.

## Stocks live and migration checks

- Applied StockInventory and StockPrecision to the backed-up local Development database. Existing service invoices remained visible with their original amounts. SQLite table rebuilds complete successfully; keep the pre-stock backup because interruption during a rebuild requires recovery.
- Previewed supplied `Grooming Lounge (2).xlsx`: 320 rows, all Ready, no conflicts or invalid rows. Two fractional counts prompted decimal(28,12) support; exact original counts and raw source cells are retained. Cancelled the real preview; no source stock was committed.
- Imported two synthetic lots through preview/selected commit: three available shampoo packs and two expired cream packs. Reload retained them; expired view and lot-scoped opening history showed the dated lot and correct content totals.
- Created and issued synthetic product-only invoice CENTRAL-INV-000003 for 125 at 0% tax. Stock decreased from three to two packs; history showed an opening credit of three and Bill debit of one (120 ML). View invoice navigated to Billing with the exact local invoice ID and displayed that saved product entry.
- Export action returned the success notice without a console error. The in-app browser did not expose a completed blob download event; generated workbook validity, full filtered content, safe literal values and XLSX/CSV/JSON migration round trips are verified in integration tests.
- Phone 375 x 812 and tablet 768 x 1024: document widths remained within viewport; stock tables scroll within their named regions. Overrides reset. No browser console errors observed.
- Final complete backend suite: 106 passed. Complete frontend suite: 71 passed; focused stock UI tests also passed after quantity-display changes. Production Vite build and .NET Release publish passed. Both EF models have no pending changes and the idempotent SQL Server script includes both stock migrations.
- SQL Server live execution/concurrency is still a deployment check. Purchase/vendor documents, consumption, transfers, adjustments and historical ledger migration are separate planned modules. Importing current balances does not recreate them.

## Product list verification

- Full backend suite: 116 passed, zero failed. Full frontend suite: 78 passed, zero failed. Production Vite build and .NET Release publish passed. Both EF provider model checks report no pending changes. Idempotent products-sqlserver.sql generated for deployment review; no live SQL Server application was performed.
- Applied the ProductCatalogue SQLite migration after backing up the local Development database to salon-development.pre-products-backup.db. Existing stock products retain unknown MRP; it is not fabricated from their sale price.
- Running HTTP API smoke: created a synthetic 50 ML product with barcode 00000998 and MRP 175; changed MRP to 195 and verified sale price remained 175 after reloading. Imported one synthetic 100 ML catalogue row with barcode 00000999 through preview/commit and verified repeat preview classified it AlreadyImported.
- Stock quantities before/after catalogue operations matched. Existing invoice IDs/numbers/status/totals, service/product line references/descriptions/quantities/prices, stock lots and stock movements exactly matched the pre-upgrade SQLite backup after migration and the synthetic catalogue smoke.
- No real legacy product workbook was supplied or imported. The supplied screenshot is a functionality reference. Synthetic catalogue records remain in the local Development database only.
- Live browser visual/responsive verification could not run: the browser tool failed during startup while writing its runtime assets, including after a reset. UI behavior is covered by seven new Testing Library tests and the full regression/build checks; live visual inspection remains unverified for this Product list increment.

## SDK diagnosis and supplied product report follow-up

- Reproduced MSB4236 with the installed Visual Studio 2026 18.10 MSBuild 18.10.1.42706. SDK 11.0.101 is installed and requires minimum MSBuild 18.11.0 to load. Supported net11.0 IDE targeting requires Visual Studio 18.12+, as documented by Microsoft. The user chose to update the IDE personally. No installed IDE, global SDK environment or target framework was changed.
- `scripts/check-dotnet.ps1` reports this mismatch. Both reported csproj files resolve TargetFramework=net11.0 with `dotnet msbuild -getProperty:TargetFramework`; SDK-bundled command-line builds succeed.
- Product imports now accept legacy MRP-only/combined-volume reports and sale-price-only upload layouts without equating MRP with sale price. Missing legacy MRP is retained as unknown for new rows or preserved for matched updates. Price mapping previews use a v2 envelope, preventing an older preview from committing under the new interpretation.
- Supplied Grooming Lounge (3).xlsx: 1,296 rows in Sheet1 with Product name/MRP/Volume/Reward/Barcode, no formulas. Live API preview: 1,273 Ready, 23 Invalid. Errors comprise 12 zero-volume rows and 13 duplicate-name/source rows with two overlaps. No rows were committed. Details saved locally in ignored artifacts/product-import-review.json.
- Follow-up validation: all 13 product API tests and 7 product UI tests passed. A subsequent focused sale-price-only test also passed after ensuring preview displays the effective preserved MRP. Vite production build and Release publish passed. No schema migration was needed. Previous complete regression totals remain 116 backend / 78 frontend; the newly expanded complete backend suite was not rerun for this isolated parser change.

## Add stock / purchase verification

- Complete backend regression: 130 passed, zero failed. Complete frontend regression: 85 passed, zero failed. Production Vite build and Release publish passed. SQL Server and SQLite EF models report no pending changes; idempotent purchases-sqlserver.sql generated. SQL Server live execution remains unverified.
- Backed up the local Development database to salon-development.pre-purchases-backup.db, then applied VendorPurchases successfully. Existing stock lots and movement links were preserved through the SQLite rebuild. As with earlier FK rebuilds, keep the backup for interruption recovery.
- Running API smoke: quote for synthetic DEMO-PUR-001 created no purchase. Confirmation recorded a new synthetic vendor and two units, subtotal160, percent discount16, tax25.92, shipping20, total189.92, paid50, due139.92. Reload returned the saved receipt with its assigned PUR lot identifier.
- Repeating the same request returned the same purchase without duplicate quantity. Stock history returned Inventory purchase, credit2 and the saved PurchaseId. Catalogue MRP/sale price remained unchanged with the update-prices option off.
- Existing invoice IDs/numbers/status/totals and invoice line quantities/prices/descriptions matched the pre-upgrade backup. Every pre-existing stock lot retained its original opening/current quantity. Only the synthetic receipt, supplier, lot and movement were added by the live smoke. No real supplier purchase data was imported or posted.
- A live visual/responsive browser check was blocked by the browser tool's runtime asset startup failure. No browser actions occurred; UI behavior is covered by the seven new Testing Library tests and the complete frontend/build run. Add Stock visual verification remains unverified.

## Vendors verification — 1 January 2027

- Complete regression passed: 141 backend and 94 frontend tests, zero failed. Eleven new vendor API tests cover full profile fields/versioning, contact uniqueness, archive/recovery, linked snapshot preservation, actual purchase-created vendor enrichment, currency-separated receipt totals, atomic/replayed and stale imports, optional-column preservation/effective preview values, duplicate-name review, literal XLSX/CSV/JSON round trips, pagination/export scope and branch/role/CSRF checks. Eight vendor UI tests plus Add Stock preselection and receipt-link assertions cover forms, retained errors, edit/version payloads, archive/restore, search/sort/page/export, profiles and import selection.
- Production Vite build and Release publish passed. Both EF provider models report no pending changes, including SQLite with the explicit --sqlite design-time argument. Generated schema/vendors-sqlserver.sql. Live SQL Server execution remains unverified.
- Backed up the local database to App_Data/salon-development.pre-vendors-backup.db, then successfully applied the additive VendorDirectory SQLite migration. Before synthetic smoke data was created, every pre-existing vendor field, purchase/line, stock lot/movement and invoice/line matched the backup exactly.
- Running API smoke: owner login/Central selection, synthetic six-field vendor create/reload/edit/archive/restore and purchase autocomplete passed. A new synthetic LOCAL-VENDOR-VERIFY-001 receipt posted 1 unit, total80, paid50, due30. Replayed request retained one receipt/quantity. Editing the vendor changed its current profile while the posted receipt retained the original name and stable vendor ID. Profile totals and linked purchase retrieval matched that receipt.
- Imported one synthetic vendor through preview, selected commit and replay. Purchase, lot and movement counts were unchanged by profile import. XLSX/CSV/JSON exports returned valid expected structures. No real source supplier records were imported; no vendor workbook was supplied. Synthetic verification records remain only in local Development data.
- The built frontend is served by the local .NET app on localhost:5080. Live browser visual/responsive verification was blocked by the browser tool failing during startup while writing kernel assets (path not found). No browser actions occurred. Automated UI coverage passed; visual/responsive inspection remains unverified for this increment.
- Work remains local and uncommitted. No push, external deployment, supplier messages or banking actions were performed. Later supplier payments, credit allocations and historical purchase-document migration remain separate scope; see vendors.md.

## Product consumption verification — 1 January 2027

- Complete regression passed: 156 backend / 104 frontend tests, zero failed. Fifteen consumption API cases cover FEFO allocation, expiry exclusion, content precision, aggregate multi-row rollback, stable request replay/conflicts, correction and cancellation stock reversals, failed-correction preservation, active/version/date validation, atomic/replayed source imports, ambiguous providers/missing products, native round trips, filter/export scope, branch/role/CSRF, concurrent oversell prevention, cancelled native migration and both Excel date systems with retained time.
- Nine consumption UI tests cover product/provider autocomplete and versions, packs/content review, retained failed-submit/retry state, multiple rows/general salon use, filters/sort/page/export, reasoned edit/cancel payloads, explicit import stock acknowledgement, invalid/repeated row selection, entry links and provider-filter deep links. Stock UI coverage additionally verifies consumption movement links and direct product-history navigation. The complete UI suite passed after the final frontend changes.
- Final source-identity and explicit UTC response refinements were followed by focused consumption integration checks. Event identity fallback excludes quantity and remarks so changed usage conflicts rather than deducting a second event. Decimal fingerprints normalize database formatting; reloaded consumption timestamps explicitly carry UTC for browser timezone rendering. Excel timestamp retention is opt-in for consumption, preserving existing date-only adapters.
- Production Vite build and Release publish passed. Consumption loads as a separate local chunk; the main JS chunk remains below the 500 KB warning threshold. Both EF provider models report no pending changes. Generated schema/consumption-sqlserver.sql. Live SQL Server migration/concurrency execution remains a deployment check.
- Stopped the local app, backed up SQLite to App_Data/salon-development.pre-consumption-backup.db and successfully applied ProductConsumption. The SQLite foreign-key upgrade rebuilds StockMovements; keep the backup for interruption recovery. Before smoke writes, every pre-existing invoice/line, purchase/line, vendor, catalogue product, stock lot/movement and employee matched the backup. PRAGMA foreign_key_check returned no errors.
- Running API smoke created only a synthetic 120 ML product/opening lot with three packs. Recording 60 ML against an existing local provider deducted 0.5 packs. Stable replay retained 2.5 packs. Correction to 30 ML left 2.75, cancellation returned all three, and the retained entry showed three revisions. Repeated cancellation was rejected. Stock history linked usage debits and exact-lot reversal credits to that entry.
- Reviewed import of one synthetic active 60 ML usage deducted 0.5 packs once; retry and repeat preview did not deduct again. A selected two-row import requiring four packs against 2.5 available rolled back entirely. XLSX/CSV/JSON exports re-previewed as AlreadyImported. No supplied real source consumption records were posted; no populated source consumption workbook was supplied.
- The built local app runs on localhost:5080. Browser visual/responsive checking was blocked by the existing browser tool runtime asset startup error (path not found), so no browser actions occurred. UI behavior is automated-tested; live visual/responsive inspection remains unverified for this increment.
- As requested, active imports always deduct current stock. Migration must use pre-consumption opening balances to avoid double deductions with already-net current balances. Cancelled native rows retain cancelled audit history with zero net effect. Historical lot-allocation/revision-ledger transfer, service recipes, transfers and costing remain separate scope. Work is local and uncommitted; no push/external deployment occurred.

## Daily report verification — 1 January 2027

- Complete regression passed: 167 backend and 112 frontend tests, zero failed. Eleven new report integration cases cover mixed service/product invoice subtotals, discounts/exclusive tax, split receipts, prior-day collections, advance receipt/application without duplicate cash, nonadditive closing balances, opening carry, empty dates, correction-date voids/reversals, branch-local midnight, draft exclusion, methods, paged source links, currency/branch/role/range validation and numeric/formula-safe exports. A reused receipt request identity case verifies that original payment payload linkage distinguishes a later advance allocation from an original direct invoice receipt.
- Seven report UI tests cover branch-local today, date/currency filters, retained server validation errors, invalid date ordering, Clear/Last 7 days, applied-range export scope/errors, source-document activity pagination/links, unavailable-column visibility, date deep links and Owner guard. One Billing UI case verifies receipt deep links open the Payments view and clear their query on close. The complete frontend suite passed after route splitting and billing-link changes.
- Production Vite build and .NET Release publish passed. Reports and Vendors use separate local route chunks; the main JavaScript chunk is about 481 KB. Both EF provider models report no pending changes. Daily report introduces no new tables/migration and startup applied no database changes.
- Local running API read-only reconciliation used seven branch-local days. Every day’s sales, collections, payment-method sum, pending closing balance and unused advance matched independent calculations from SQLite invoice, receipt and allocation events. The footer used final-day closing balances and summed flows. All report source-document links resolved to their exact existing billing records.
- Native XLSX, CSV and JSON exports succeeded for the same applied range. CSV contained seven days plus header/total; JSON totals matched the API report. Integration tests validated Open XML structure, numeric amount cells and literal/formula-safe branch text. No report importer or financial transaction posting was added.
- Financial and stock records before/after the live checks matched exactly: invoices/lines, receipts/allocations, stock lots/movements and vendor purchases/lines. Only normal login/session and export audit records were written. No source financial data was imported or invented for this increment.
- Live browser visual/responsive checking was blocked by the browser tool failing at startup while writing kernel assets (path not found). No browser actions occurred. Automated UI behavior and production build passed; live visual inspection remains unverified.
- Package/membership/wallet sales, appointment-specific advances, inclusive tax, rewards redemption and separate payment-app/cheque breakdowns remain explicitly Unavailable because the current billing records do not contain them. Reporting uses chosen branch timezone, a single currency and event-date corrections; see daily-report.md. SQL Server live execution remains a deployment check. Work is local and uncommitted, with no push or external deployment.

## Day summary verification — 1 January 2027

- Complete backend suite passed: 176 tests, zero failed. Complete frontend suite passed: 119 tests, zero failed. Nine new API tests cover the 23 screenshot metrics, unavailable field semantics, completed-appointment distinct/first-visit counts, multi-day uniqueness, branch-local midnight, imported-client-summary exclusion, active expense/currency/date totals and current edits, financial equality with Daily report, online UPI+BankTransfer classification, search/sort/pagination/export scope, valid numeric/formula-safe XLSX/CSV/JSON and branch/Owner/query guards. Expense-only currency selection was also verified through the Daily report reader, preserving tab navigation compatibility.
- Seven UI tests cover two-column layout, integer count units, tax components/unavailable values, date/currency filters and retained errors, scope links between report tabs, search/sort/pagination, full-matching export with applied dates and failures, date validation/Clear/recent range, empty-result recovery, deep links and Owner-only requests. Existing Daily report tests and all frontend regressions passed with shared Reports navigation.
- Per the user’s explicit answer, Today's Clients uses distinct clients with completed appointments starting in the selected branch-local range. Today's new clients uses the first known completed appointment date. It does not use invoice issue dates, profile registration or imported client first/last-visit snapshots. Counts are independent of invoice currency and are not summed daily unique counts.
- Production Vite build passed; Reports loads local shared navigation/style and separate report chunks. Initial publish encountered a Windows lock from the still-running local app; after stopping that app, Release publish completed successfully. Both EF provider model checks report no pending changes. The report adds no schema or migration; local startup applied none.
- Live read-only verification loaded all 23 summary rows for seven dates. Shared financial values matched Daily report; independent SQLite calculations matched current completed-visit/distinct-first-client counts and active expense totals by SpentOn/currency. Search and pagination worked. XLSX/CSV/JSON exports included every matching row despite a one-row page size; CSV contained header plus 23 rows, and JSON values matched the API result.
- Billing invoices/lines, receipts/allocations, appointments/items, clients, expenses, vendor purchases/lines and stock lots/movements were identical before/after the live read/export check. Only normal session and export audit records were written; no source data was imported or fabricated.
- The local app is running on localhost:5080. Live visual/responsive checking remained blocked by the browser tool’s kernel-asset startup error (path not found). Automated UI behavior/builds passed; live visual inspection is unverified.
- Current completed status and saved appointment start dates define visits; expense totals use current active register values. Later corrections can restate these operational counts/expenses because those modules do not have historical status/expense-event ledgers. Commission/wallet/rewards/payment-app figures remain explicitly unavailable. See day-summary.md. Work remains local and uncommitted, with no push or external deployment.
