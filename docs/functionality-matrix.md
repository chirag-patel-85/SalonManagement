# Functionality matrix

This is the implementation contract for an independently hosted salon application. All names, fixtures, artwork, and assets are local to this project. No runtime dependency on another salon application's pages, images, data, or services is permitted.

Status: **Implemented** means usable in this release and covered by focused tests; **Partial** identifies delivered core functions with remaining scope; **Planned** means documented only. A navigation placeholder does not count as implementation. Business rules marked **Confirm** need owner examples before development. Prior interface observations establish candidate scope, not verified accounting rules. Phase 2 implementation details and chosen scheduling rules are in [phase-2.md](phase-2.md). Delivered service billing and collection rules are in [phase-3.md](phase-3.md).

## Foundation and operational modules

| ID | Module | Scope / actions | Data and dependencies | Phase | Status | Acceptance criteria / outstanding rules |
|---|---|---|---|---|---|---|
| F01 | Sign-in | Email/password, validation, failed-login feedback, password visibility | Identity users, password hashes, roles | 1 | Implemented | Valid login creates an HttpOnly cookie and revocable session; invalid input fails; repeated failures lock out account; no access tokens in browser storage. |
| F02 | Session | Current user, expiry, logout, refresh restoration | WorkspaceSession, Identity security stamp | 1 | Implemented | Reload restores authenticated user; expired/revoked cookies return 401; logout invalidates replayed session cookie. |
| F03 | Branch access | List assigned active branches; select/change branch | Branch, UserBranch, session | 1 | Implemented | A branch must be selected; unassigned/inactive branches return 403 even with a crafted request; selection persists per session. |
| F04 | Workspace shell | Responsive navigation, account, branch context, module placeholders | Authentication and F03 | 1 | Implemented | Sign-in, selection, and workspace work on desktop/mobile; future features explicitly labelled as planned; no fabricated sales metrics. |
| F05 | Audit foundation | Record successful login/logout and branch selection | AuditEvent | 1 | Implemented | Events record actor, UTC timestamp, action, and branch where applicable; no passwords or tokens logged. |
| F06 | User administration | Invite/create users, deactivate, assign roles/branches, password recovery | Identity, UserBranch, Employee | 2 | Partial | Owner can create a schedule-only ServiceProvider account linked to a provider/current branch; inactivation revokes access. General invitations, role/branch administration and recovery remain planned. |
| F07 | Branch administration | Salon identity, contacts, currency/time zone, working hours, active status | Branch, BranchSettings | 2 | Partial | Assigned branch list and selected-branch profile/contact/local-logo/hours editing implemented. Hours respect future appointments. Currency/timezone, provisioning, access assignment and activation changes remain separate scope. |
| F08 | Service catalogue | Categories, duration, regular/member price, audience, rewards, website visibility, migration | ServiceCategory, SalonService, ServiceImportBatch | 2 / Add & Manage | Implemented core | Inline add/edit; searchable category modal; filters, sortable pagination, reversible delete/restore; native XLSX/CSV/JSON import/export with preview/source identity. Zero duration is retained for billing but blocked for scheduling. Public website behavior remains planned. |
| F09 | Providers | Profiles, working hours, specialties, commission, status | Employee, ProviderCommission, ProviderDocument, Identity | 2 / 6 | Partial | Public scheduling profile plus Owner-only salary/emergency details, photo/ID uploads, global/service-specific commission rules, active/inactive management, exports and schedule-only accounts implemented. Earned commissions, leave and production file-retention policies remain planned. |
| F10 | Staff | Type/department, profiles, working hours, salary metadata | Employee, SalaryEntry; optional Identity user | 2 / 6 | Partial | Owner-managed Staff/Provider records and working hours retained; salary history can select either employee type. General staff account administration remains planned. |
| F11 | Clients | Add/edit profile; search/filter, import/export, segmentation | Client | 2 | Implemented core | Branch-scoped modal profiles, assignment, autocomplete filters, sorting/paging, invite reveal, recoverable archive, WhatsApp draft and 60/120-day segmentation. Reviewed native XLSX/CSV/JSON import/export preserves source IDs and snapshots; see clients.md for limits. |
| F12 | Client 360 | Visits, spend, feedback, membership, packages, wallet/rewards | Appointment, Enquiry; future transactional modules | 2–7 | Partial | Profile summaries combine retained import snapshots, completed appointments and issued walk-in invoices. Recent appointment/enquiry history, booking shortcut and a client-filtered billing/balance view implemented. Spend, feedback, membership, packages and wallet/rewards await their source modules. |
| F13 | Enquiries | Lead source/type, representative, response, follow-up, status | Enquiry, Client, AuditEvent | 2 | Partial | Create/edit/search, status/temperature/follow-up filters, representative, response and atomic conversion to a new/existing client implemented. Dedicated activity timeline and source/owner filters remain planned. |
| F14 | Appointments | Client, source, multiple services/providers, time slots, notes/status | Appointment, AppointmentItem, Employee | 2 | Implemented | Create/detail/reschedule, server-calculated snapshots, availability checks, provider/client conflict rejection, idempotency, concurrency and lifecycle implemented; UTC storage with branch-local display. Payments/advances belong to Phase 3. |
| F15 | Calendar | List/day/week/month, provider columns, status indicators, navigation | Appointment projections | 2 | Implemented | Shared booking records, provider/status filters, date navigation and appointment detail/edit implemented; branch-local boundaries and mobile scroll regions verified. |
| F16 | Web booking | Customer intake, availability, confirmation, history | Public API boundary, appointments | 2 | Planned | Confirm customer-facing scope, identification, abuse controls, cancellation, and payment integration before implementation. |
| F17 | Billing | Service quantities, fixed/percent discount, explicit exclusive tax and notes | Invoice, InvoiceLine | 3 | Partial | Draft/create/edit/issue and immutable snapshots implemented. Tax defaults to 0%; totals use two-decimal minor units. Product autocomplete/lines now issue stock deductions and void restores the same lots. Packages, memberships and coupons remain later billing scope. |
| F18 | Collections | Split/partial payments, advances, dues, receipts, transaction reference | PaymentReceipt, PaymentAllocation | 3 | Implemented | Atomic collection/allocation, idempotent retries, credit and due limits, version checks and concurrent-request tests. Method labels do not initiate payments. |
| F19 | Corrections | Void invoice / reverse incorrect receipt | Invoice, PaymentReceipt, PaymentAllocation | 3 | Partial | Owner-only reasoned corrections retain documents and allocation history. Void restores receipt credit; reversal reopens dues. Partial credit notes and external refunds remain planned. |
| F20 | Invoice output | Preview, print/PDF, receipt delivery | Persisted invoice/receipt snapshots | 3 | Partial | Reviewed document and local print stylesheet implemented; browser print can save PDF. Server PDF export and automated delivery remain planned. |
| F21 | Product catalogue | Units, volume, barcode, MRP, sale prices, rewards | StockProduct | 4 | Partial | Product list CRUD/archive/restore, MRP separate from sale price, volume/unit locks, unique text barcodes and reward settings, filters/sort/paging and reviewed XLSX/CSV/JSON master imports/exports implemented. No stock or reward-ledger mutations; unit conversion and reward accrual remain planned. See products.md. |
| F22 | Vendors | Contacts, GST, company details, linked purchases, receipt totals | ProductVendor, VendorImportBatch, StockPurchase | 4 | Implemented core | Owner branch CRUD/archive/restore, search/sort/pagination, XLSX/CSV/JSON exports and reviewed atomic imports. Shared Add Stock vendor IDs/autocomplete, profile receipt links and currency-separated totals. Later payments and credit allocation remain planned. See vendors.md. |
| F23 | Stock receipt | Purchase invoice, batch, expiry, costs, tax, shipping, payments | StockPurchase, StockPurchaseLine, StockLot, StockMovement | 4 | Implemented core | Owner quote/review/post, vendor/product autocomplete, multi-lot receipts, authoritative costs and paid/due/credit snapshots. Atomic/idempotent stock posting and purchase history links. Returns/corrections and later payment workflows remain planned. See purchasing.md. |
| F24 | Stock/current history | Availability, lots, movement history, low-stock alerts | StockProduct, StockLot, StockMovement, StockImportBatch | 4 | Implemented core | Available aggregation, expired lots, filters/sort/paging, XLSX/CSV reports, reviewed opening imports, lot migration backups and history invoice links. Invoice issue/void is atomic and stock-safe. Purchases and consumption now link into movement history. Low-stock alerts and general adjustments remain planned; see stocks.md. |
| F25 | Product consumption | Multi-row product/provider usage, packs/content quantities, remarks, history | ProductConsumption, ConsumptionChange, ConsumptionSubmission, ConsumptionImportBatch, StockMovement, Employee | 4 | Implemented core | Owner add/review, atomic FEFO stock deductions, versioned correction/cancellation with original-lot credits, provider/product/date/status filters, search/sort/paging, XLSX/CSV/JSON exports and reviewed stock-deducting imports. Stock and provider usage deep links. Service recipes, transfers and costing remain planned. See consumption.md. |
| F26 | Branch transfers | Transfer products/provider/staff | Transfer, TransferLine, EmployeeBranch | 4 | Planned | Confirm receipt/dispatch steps; paired movement entries; permission to both branches. |
| F27 | Expenses | Add/edit date, type, recipient, amount, payment mode, payer/description; filter/search, export/import | Expense, ExpenseImportBatch | 4 (first item delivered) | Implemented | Owner-only branch register, exact minor-unit totals, Excel-compatible/CSV/JSON export, legacy preview/validation/duplicate review and atomic import. See expenses.md. Expense records do not initiate payments or vendor-ledger movements. |
| F28 | Coupons | Amount/percent, minimum bill, max benefit, validity, per-client limit | Coupon; future CouponRedemption | 3 / 5 | Partial | Full branch coupon catalogue CRUD/search/sort/paging, caps, limits, rewards and recoverable deletion implemented. Bill application, usage enforcement, stacking and points interaction remain deferred billing work. |
| F29 | Packages | Compose services/quantities, sale, expiry, redemption | ServicePackage, PackageItem; future ClientPackage, PackageRedemption | 5 | Partial | Catalogue create/view/edit, autocomplete service rows, worth/savings, duration/fixed date, filters/sort/paging and recoverable delete/restore implemented. Sales, purchased expiry, entitlements/redemption and source-file migration remain planned. |
| F30 | Membership | Sale, duration, discounts, thresholds, rewards boost | Membership; future ClientMembership | 5 | Partial | Full definition catalogue with independent discount types, duration, thresholds/condition, points purchase/boost, CRUD and recovery implemented. Client purchases, renewal, eligibility evaluation and benefit application remain planned. |
| F31 | Wallet | Recharge, expiry, debit, receipt/history | WalletEntry, Payment | 5 | Planned | Ledger sum is authoritative; concurrency-safe debit; expiry/refund rules agreed; never edit balance directly. |
| F32 | Reward points | Earn/redeem, conversion, max redemption, referrals | BranchSettings; future RewardEntry, RewardRule, Referral | 5 | Partial | Versioned points/price conversion and maximum redemption settings implemented. Accrual, debit, referrals and rule snapshots require the future points ledger/billing integration. |
| F33 | Follow-up centre | Birthdays, anniversaries, enquiry, dues, low stock, irregular clients | Read models across modules | 5 | Planned | Confirm horizons and irregular-client definition; branch-aware lists with controlled messaging. |
| F34 | Reminders | Service interval, birthday/anniversary, appointment, expiry, dues | ServiceReminder, BranchSettings; future NotificationJob | 5 | Partial | Service-template CRUD/active state, completed-visit due preview and reminder preference settings implemented. No messaging delivery, scheduler, consent, retry or outbox integration is configured. |
| F35 | Feedback | Capture ratings/comments, moderation, export | Feedback | 7 | Planned | UTF-8/emoji round trip; Confirm rating scale, visibility, moderation and invitation flow. |
| F36 | Attendance | In/out, employee selection, month/year reports | AttendanceEvent, Employee | 6 | Planned | Confirm overnight shifts, corrections, holidays and biometric integration scope. |
| F37 | Salary | Salary entries, advances, comments/history | SalaryEntry, Employee | 6 | Implemented manual register | Owner-only recorded history with salary/advance/bonus/deduction, employee snapshots, retry protection, filters/full totals, recovery and XLSX/JSON export. No money transfers, statutory payroll calculation or automatic expense posting. |
| F38 | Commission | Provider/item rules, calculated earnings/history | Employee, ProviderCommission; future CommissionEntry | 6 | Partial | Global service/product percentages and per-service overrides/default fallback implemented. Earned commissions, split/refund/package rules and payout reconciliation remain planned. |
| F39 | Settings | Holidays, reward conversion, reminder toggles, billing settings | BranchSettings, BranchHoliday, version tokens | 2–6 | Partial | Independent versioned preference/reward/holiday saves and branch-hours editing implemented; holidays block bookings and protect existing appointments. Billing settings and external delivery remain future work. |
| F40 | Legacy self-assessment | Potential assessment form/register | Restricted records if retained | 8 decision | Planned / scope decision | Confirm whether required at all; default backlog only; agree purpose, retention, and access before collecting sensitive answers. |

## Reporting catalogue

All report screens below are **Planned**, Phase **7**, with supporting reconciliation work built alongside transaction modules. Reports must enforce branch permissions on both screen and export; use date boundaries in the branch time zone; distinguish invoiced revenue, collections, advances, wallet/rewards and outstanding dues; and match fixtures to the smallest currency/base unit. Export formats and maximum date ranges remain to be agreed.

| ID | Report | Filters / measures |
|---|---|---|
| R01 | Daily report | Implemented core: inclusive dates/currency, service/product sales, discount/exclusive tax, receipts, advances/allocations, opening/closing dues and method totals; correction-date reversals, paged source links, XLSX/CSV/JSON exports. Unsupported billing/app categories explicitly unavailable. See daily-report.md. |
| R02 | Day summary | Implemented core: 23 metric rows using Daily report totals, completed-appointment distinct/new-client counts, expense totals, date/currency filters, search/sort/pagination and XLSX/CSV/JSON exports. Unsupported ledger fields explicit. See day-summary.md. |
| R03 | Billing report | Date, provider, service; invoice, client, amount, paid/due, items, user. |
| R04 | Enquiry report | Date, type/source/status/representative; lead follow-up and conversion. |
| R05 | Provider report | Date, provider, item type; sales, allocated services and commission. |
| R06 | Received pending payments | Receipt date, invoice/client, method and amount. |
| R07 | History | Appointment, invoice and wallet activity; searchable views. |
| R08 | Balance report | Date/payment mode; agreed opening/closing and movement definitions. |
| R09 | Additional report index | Navigation to detailed reports; no separate financial calculation. |
| R10 | Attendance report | Employee type, person, month/year, in/out and adjustments. |
| R11 | SMS history | Date, recipient, sender, content, credits, status, delivery timestamp. |
| R12 | Sales report | Revenue by item type, tax, discount, advances; agree revenue recognition. |
| R13 | Employee performance | Date/employee; targets and metrics require confirmation. |
| R14 | Job card | Date/provider; client, services, quantity, value, collected revenue definition. |
| R15 | Collection report | Date/invoice; receipts by payment mode and allocation. |
| R16 | Expense report | Date/type/method; recipient, actor, amount, notes. |
| R17 | GST/tax report | Date/invoice; taxable bases and inclusive/exclusive tax components. |
| R18 | Service sales | Date/category; paid/package counts, discounts and revenue. |
| R19 | Product purchase | Date/vendor; quantities, cost, shipping, discounts, tax, paid/due. |
| R20 | Product sales | Date/product/client; quantities, value, tax, payment, provider/seller. |
| R21 | Product usage | Date/client/product/provider/source; stock lot, base quantity and unit. |
| R22 | Membership report | Date/type/client; sale, amount, validity and status. |
| R23 | Upsell report | Date/client/provider; attribution definition must be agreed. |
| R24 | Wallet recharge | Date/client/method; cash received versus promotional credit and expiry. |

## Phase 1 verification contract

1. Fresh checkout restores/builds with documented .NET/Node versions and starts against local SQLite.
2. Both development accounts authenticate; wrong credentials fail without exposing account existence.
3. Before selection, protected workspace returns 409. Selection is an authenticated CSRF-protected action.
4. Owner sees two branches; receptionist sees one. Crafted requests cannot select any other branch.
5. Selection survives frontend reload and can change within the same authenticated session.
6. Removing assignment or deactivating branch invalidates workspace access immediately.
7. Expired, disabled-user, revoked and security-stamp-invalid sessions return 401. Logout revokes the server session.
8. Missing CSRF token is rejected for mutations, including login; cookie never stored in JavaScript storage.
9. UI shows useful loading/error states; form labels, keyboard focus, and mobile navigation are usable.
10. SQL Server migration and schema script exist; runtime SQL Server verification is a separate environment check.

## Decisions required for remaining phases

Phase 2 uses branch-isolated clients and masters, Owner-only master changes, operational access for assigned staff, normalized phone deduplication and the scheduling lifecycle documented in phase-2.md. Capture examples for remaining tenancy/user administration, advanced schedules, public booking, tax/discount/rounding, invoice numbering/corrections, package/member eligibility, wallet/points, stock precision, payment gateways, notification providers and imports. Development uses synthetic data only.

Project-wide requirement: each module must support planned source-data migration through explicit export/import mappings, reviewable validation and duplicate protection. Expenses is implemented first; other migration adapters remain planned. See [data-migration.md](data-migration.md).
