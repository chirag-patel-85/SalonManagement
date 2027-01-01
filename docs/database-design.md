# Database design

## Current operational schema (Phase 2)

Phase 2 adds ServiceCategories, Services, Employees, Clients, Enquiries, Appointments and AppointmentItems, plus Branches.ScheduleRevision. These are implemented tables, not just proposed entities. Composite branch/entity foreign keys prevent linking another branch's service, provider, client or category. Operational records have application-generated GUIDs, timestamps and optimistic Version tokens; appointment items preserve service/provider names, duration, price and UTC interval snapshots. Unique indexes cover branch/category name, branch/service code, branch/employee code, branch/client normalized phone and branch/booking request ID. See [Phase 2](phase-2.md) for transaction, version, range and status rules.

## Current Clients directory schema

Clients adds stable ClientCode/InviteCode, optional branch-safe AssignedEmployeeId, SourceSystem/SourceRecordId/SourceMetadataJson, ImportBatchId and raw imported first/last visit, service/provider labels, last bill amount (decimal 19,4) and points snapshots. Branch/code, branch/invite and branch/source identity indexes prevent collisions. Existing clients receive references derived from their GUIDs during upgrade.

ClientImportBatches stores the preview filename, actor, rows, selected commit rows, request identity, timestamp and imported count. It supports atomic, replay-safe selected-row imports. Composite branch foreign keys protect assignment and provenance links. Public client DTOs explicitly exclude employee private fields and import batch contents. Retained points and historical labels are informational snapshots; no ledger, invoices or appointments are fabricated. See [Clients](clients.md) and [SQL Server upgrade](schema/clients-sqlserver.sql).

## Current stock schema

StockProducts holds product/pack/unit/sale price plus nullable MRP, unique optional barcode, reward settings and source provenance. ProductImportBatches stores versioned matched-row review and selected import commits. StockLots holds opening/current decimal(28,12) quantities, expiry and source identity, StockMovements retains opening/bill/void deltas and invoice links, and StockImportBatches supports preview/selected commit replay. Composite branch foreign keys protect all links. InvoiceLines now accepts a nullable ServiceId and optional ProductId, preserving existing service references. Issue/void shares the branch transaction lock to prevent overselling and retain exact lot reversals. See [Stocks](stocks.md) for precision, migration and snapshot boundaries.

## Vendor purchase schema

ProductVendors, StockPurchases and StockPurchaseLines now persist supplier receipt snapshots and charges/paid amounts. StockLots.PurchaseLineId/SalePriceMinor and StockMovements.PurchaseId link physical receipts to stock. Branch-safe foreign keys, vendor invoice/request uniqueness, optimistic product/vendor checks and the shared branch write lock protect receipt posting. See [Purchasing](purchasing.md).

## Current vendor directory schema

ProductVendors adds Email, Address, CompanyDetails, SourceSystem/SourceRecordId/SourceMetadataJson and a unique branch/source identity index. Existing normalized-contact uniqueness and StockPurchase vendor IDs remain intact. VendorImportBatches stores branch/actor, versioned review rows, selected-row/request replay identity and saved count. VendorDirectory migrations are additive in both providers. Profile totals are computed from saved receipt snapshots; no supplier-payment ledger is created. See [Vendors](vendors.md).

## Current consumption schema

ProductConsumptions links branch products and optional service providers with entered Packs/Content quantities and decimal(28,12) pack deductions, snapshot names/units, timestamp, assigned-by/recording-user and source identity. ConsumptionChanges retains revisions/reasons; ConsumptionSubmissions and ConsumptionImportBatches provide atomic request/selection replay. StockMovements gains branch-safe ConsumptionId and revision links for FEFO debits and exact-lot reversal credits. The shared branch write lock protects consumption against billing and receipt races. See [Consumption](consumption.md).

## Current billing schema (Phase 3)

Invoices, InvoiceLines, PaymentReceipts and PaymentAllocations are implemented. Branches adds InvoiceSequence and ReceiptSequence. Money uses integer minor units; invoice identity/price snapshots become immutable on issue. Composite branch foreign keys, request-key/number uniqueness, version tokens and serializable branch transactions enforce collection and allocation integrity. Corrections retain documents and mark allocations reversed. See [Phase 3](phase-3.md) for the calculation, ledger, migration and API rules.

The remaining broad domain proposal below remains a roadmap; loyalty, supplier payment allocation, automated service recipes and payroll accounting tables remain proposed. Where the proposal differs from the implemented billing tables, the Phase 3 schema and EF migrations are authoritative.

## Identity and branch foundation (Phase 1)

Entity Framework Core 11 with ASP.NET Core Identity. SQL Server is the deployment provider; SQLite is a zero-service Development/Testing provider. SQL Server and SQLite use separate migration assemblies. Phase 2 adopts recognized Phase 1 EnsureCreated databases into the SQLite baseline and upgrades them non-destructively; do not recreate an existing development database.

| Table | Key | Important columns / relationships |
|---|---|---|
| AspNetUsers | string Id | Identity password hash/stamp, normalized email/name, lockout counters; DisplayName (120), IsActive. Unique normalized username and required unique-email behavior through Identity. |
| AspNetRoles | string Id | Role name/normalized name; Owner and Receptionist development fixtures. |
| AspNetUserRoles / Claims / Logins / Tokens / RoleClaims | Identity defaults | Framework-managed relationships. No custom cryptography or plaintext passwords. |
| Branches | Guid Id | Unique Code (30), Name (120), Address (300), TimeZoneId (80), CurrencyCode (3), IsActive, CreatedAtUtc. |
| UserBranches | (UserId, BranchId) | Assignment only. Restrictive foreign keys to user and branch. Owner role does not bypass assignment checks. |
| WorkspaceSessions | Guid Id | UserId FK, nullable SelectedBranchId FK, CreatedAtUtc, ExpiresAtUtc. User/expiry index. Selection belongs to this session, so different browsers may work in different branches. |
| AuditEvents | long Id | UserId (450), optional BranchId, Action (80), OccurredAtUtc; branch/time index. Actor/branch identifiers intentionally retained as historical values without cascading-delete FKs. No passwords, message bodies or tokens. |

```mermaid
erDiagram
  AspNetUsers ||--o{ AspNetUserRoles : has
  AspNetRoles ||--o{ AspNetUserRoles : grants
  AspNetUsers ||--o{ UserBranches : assigned
  Branches ||--o{ UserBranches : contains
  AspNetUsers ||--o{ WorkspaceSessions : opens
  Branches o|--o{ WorkspaceSessions : selected
```

### Session and branch integrity

- The Identity application cookie contains user identity, roles/stamp and an opaque workspace-session ID. It is HttpOnly, SameSite Strict, eight hours, and Secure outside local Development/Testing. No authentication material goes into localStorage/sessionStorage.
- Every authenticated request checks active user, Identity security stamp and live session/expiry. Logout deletes the session; replaying its cookie cannot restore it.
- `GET /api/branches` returns only active branches assigned to that user. A stored selection is not proof of authorization: selection and workspace access query assignments again.
- A session may have no selection. The workspace endpoint returns 409 until a valid branch is selected. A revoked/inactive selected branch returns 403. `me` returns no selected branch when access is unavailable.
- Audit records are written with successful login/logout/selection. Operational audit query/export, retention cleanup, expired-session cleanup and user administration are later-phase work.
- Phase 1 defines role claims but exposes no role-management API. Branch assignment is the operative access boundary. Future privileged actions must use explicit authorization policies.

## Planned operational model — not yet created

The following design is a starting proposal for later migrations. Implement each domain as its phase is delivered; do not confuse these proposed tables with currently available APIs.

```mermaid
erDiagram
  Branches ||--o{ BranchServices : offers
  Services ||--o{ BranchServices : configured
  ServiceCategories ||--o{ Services : groups
  Clients ||--o{ ClientBranches : visits
  Branches ||--o{ ClientBranches : serves
  Employees ||--o{ EmployeeBranches : works
  Branches ||--o{ EmployeeBranches : assigns
  Clients ||--o{ Enquiries : contacts
  Branches ||--o{ Appointments : schedules
  Clients ||--o{ Appointments : books
  Appointments ||--|{ AppointmentItems : contains
  Services ||--o{ AppointmentItems : reserves
  Employees ||--o{ AppointmentItems : provides
  Clients ||--o{ Invoices : billed
  Branches ||--o{ Invoices : issues
  Invoices ||--|{ InvoiceLines : contains
  InvoiceLines ||--o{ InvoiceLineProviders : allocates
  Employees ||--o{ InvoiceLineProviders : earns
  Payments ||--o{ PaymentAllocations : allocates
  Invoices ||--o{ PaymentAllocations : settles
  Vendors ||--o{ Purchases : supplies
  Purchases ||--|{ PurchaseLines : contains
  Products ||--o{ PurchaseLines : receives
  PurchaseLines ||--o{ StockLots : creates
  StockLots ||--o{ InventoryMovements : moves
  Clients ||--o{ ClientPackages : owns
  PackageDefinitions ||--o{ ClientPackages : sold
  ClientPackages ||--o{ PackageRedemptions : consumes
  Clients ||--o{ ClientMemberships : holds
  MembershipDefinitions ||--o{ ClientMemberships : grants
  Clients ||--o{ WalletEntries : owns
  Clients ||--o{ RewardEntries : earns
```

### Proposed entities and constraints

| Domain | Proposed entities and important fields | Integrity / business decisions |
|---|---|---|
| Branch settings | BranchSettings, Holiday, BranchOpeningHour | Settings scoped by branch; version financial rules; IANA time zones. Confirm tax jurisdiction. |
| Clients | Client, ClientBranch, ClientConsent | Contact/profile, normalized phone/email, optional DOB/anniversary, source, assigned provider. Confirm global versus branch visibility and duplicate policy. Consent separate per channel/purpose. |
| Services | ServiceCategory, Service, BranchService | Unique service code; duration; regular/member price, reward rule, audience, active flag. Prices branch-specific where required. |
| Employees | Employee, EmployeeBranch, ProviderSchedule, Department | Type (staff/provider), working hours, joining date, optional UserId login, salary/commission rules. Private documents stored outside web root via authorized access. |
| Enquiries | Enquiry, EnquiryActivity | BranchId, optional ClientId, contact snapshot, type/source, follow-up, assigned user, lifecycle and comments. Preserve change history. |
| Booking | Appointment, AppointmentItem | BranchId, ClientId, source/status; service/provider/start/end per item; duration/price snapshots. Composite tenant/branch validation. Confirm overlapping resources and transitions. |
| Billing | Invoice, InvoiceLine, InvoiceLineTax, InvoiceLineProvider, InvoiceAdjustment | BranchId, ClientId, unique branch/series/number, status, issued timestamp, item description/type and immutable price/discount/tax snapshots. Issued lines append/reverse rather than overwrite. |
| Payments | Payment, PaymentAllocation, PaymentReversal | Branch, client/vendor, currency, amount, method, reference, received timestamp, idempotency key. Allocate to invoices or purchases; retain unallocated advance. Prevent over-allocation in transaction. |
| Coupons | Coupon, CouponRedemption | Rule/validity/minimum bill/max benefit/per-client count; unique redemption tied to issued invoice. Confirm stacking rules. |
| Products | Unit, Product, BranchProduct | SKU/barcode, base unit, package-volume conversion, price, reorder point, active. Enforce positive conversion factor. |
| Purchasing | Vendor, Purchase, PurchaseLine, StockLot | Branch, vendor invoice, receipt time, unit/base quantities, batch/expiry, costs, tax, shipping and payments. Prevent duplicate vendor invoice where policy requires. |
| Inventory | InventoryMovement, Transfer, TransferLine | Signed base quantity, lot, branch, kind/source, actor/time, reversal link, idempotency key. Paired branch movements for transfers. Reconcile projection to movement sum. |
| Packages | PackageDefinition, PackageItem, ClientPackage, PackageRedemption | Snapshot purchased terms, service entitlements, start/expiry, quantity consumed, originating invoice. Conditional atomic redemption. |
| Membership | MembershipDefinition, ClientMembership | Terms snapshot, thresholds, period, discounts and rewards boost. Confirm eligibility, renewal and priority. |
| Wallet/rewards | WalletEntry, RewardEntry, RewardRule, Referral | Signed movement, source, rule snapshot, expiry, reversal. Client/currency ledger; base units for points agreed. Concurrency-safe debit; no editable balance column as authority. |
| Operating costs | ExpenseType, Expense, SalaryEntry | Branch/date/type, amount, recipient/employee, paid-by user, payment relation and notes. Avoid counting payment and expense twice. |
| Attendance/commission | AttendanceEvent, AttendanceAdjustment, CommissionRule, CommissionEntry | Employee/branch/time, correction trail, applied calculation snapshot and invoice allocation. Payroll/statutory features require separate scope. |
| Communication | ReminderRule, NotificationJob, NotificationAttempt, Feedback | Branch/client/channel, consent, scheduled time, idempotency key, status/retry, provider reference; UTF-8 rating/review capture and moderation. |

### Shared design rules

1. Use GUID identifiers for business entities and UTC `datetime2` timestamps on SQL Server. Store an explicit branch time zone for local-day filters. Currency is explicit per financial document.
2. Use `decimal(19,4)` for money/rates at calculation boundaries and `decimal(19,6)` for base-unit quantities; define invoice rounding to currency minor units before billing ships. Never use floating point for authoritative totals.
3. Mutable transactional aggregates get SQL Server rowversion concurrency tokens. Guard negative stock, conflicting bookings and ledger debits inside transactions with appropriate constraints/locking. A UI check alone is insufficient.
4. Every branch-owned row has required BranchId and a branch/date index. Composite keys/FKs or equivalent application checks prevent linking rows from different branches. Confirm business-level tenancy before implementing global client/product sharing.
5. Posted invoices, payments, inventory, wallet and reward entries retain historical snapshots. Corrections use reversal/adjustment rows. Restrict cascading deletion of business records.
6. Unique indexes cover branch document numbers, normalized master codes and idempotency keys. Exact external-reference uniqueness depends on business examples.
7. Report models are projections over transactional truth. Cash collection, invoice revenue, wallet liability, reward redemption and appointment advance are different measures.
8. Add outbox processing with notifications so committed business events do not depend on a successful external send. No live messaging provider is configured in Phase 1.

## Migration policy

- `backend/SalonManagement.Api/Migrations` holds the Phase 1 SQL Server migration and model snapshot.
- `docs/schema/phase-1-sqlserver.sql` is an idempotent deployment script generated from the migration; it contains schema only, no user credentials or production data.
- Development SQLite is migrated on Development startup, with data fixtures added only when `DevelopmentSeed:Enabled=true`. Existing passwords are not reset. SQLite's separate migration project preserves provider-specific schema/history; legacy Phase 1 adoption is described in phase-2.md.
- Non-Development startup neither creates/seeds a database nor runs migrations. Apply reviewed migrations as a deployment step using a suitably privileged deployment identity; runtime identity should have only needed data access.
- SQL Server connectivity and migration application must be validated against a provisioned server before deployment. Unit/integration tests use disposable SQLite, so they do not prove SQL Server-specific behavior.

## Expenses and import history

Expenses stores date/type, positive integer minor-unit amount, payment label, recipient, historical payer, description, branch currency and current recording actor. It retains source system/ID, file/row, source timestamp and raw-column metadata. ExpenseImportBatches stores parsed previews, warnings, actor, expiry basis, confirmation selection and counts. Both use branch GUID keys/versioning and restrictive composite branch foreign keys; source identity and request IDs are unique per branch. Financial collection tables are not mutated by expense entry. See expenses.md for import semantics and limits.

## Service migration provenance

SalonService now retains source system/ID, metadata and a branch-scoped ServiceImportBatch link. ServiceCategory also retains source metadata and creation batch. ServiceImportBatches stores preview values, actor/file, selected rows and commit counts. Source IDs are unique per branch/system when present; existing rows use their workspace GUID on export. Category matching uses normalized names. Recoverable deletion reuses IsActive, retaining transaction references. See services.md for imported zero-duration behavior and source-format constraints.

## Package catalogue

`ServicePackages` and ordered `PackageItems` add branch-scoped catalogue definitions with unique normalized names, version tokens, independent duration/fixed validity, decimal prices and retained service/category snapshots. Composite package/service foreign keys prevent cross-branch links. Edits replace definition rows transactionally; delete is recoverable. Sales and client redemption ledgers remain future schema. See [packages.md](packages.md).

## Administration additions

`Coupons`, `Memberships`, `ServiceReminders`, `SalaryEntries`, `BranchSettings`, `BranchHolidays`, `ProviderCommissions` and `ProviderDocuments` persist the screenshot-driven administration flows. Employee adds private Owner profile/account metadata; Branch adds a versioned contact/hours/local-logo profile. Same-branch foreign keys, reserved natural keys, request IDs and concurrency versions protect writes. Salary stores original employee labels; uploaded blobs are protected database records, not public assets. See [add-and-manage.md](add-and-manage.md).

`ManagementBranchDefaults` initializes previously added blank salon labels and zero/zero branch hours without overwriting valid operator values. The existing development database is backed up before upgrade. SQL Server scripts are generated/model-checked and need live execution verification.

## Daily report read model

Daily report derives event-day flows and as-of closing balances from Invoices/InvoiceLines, PaymentReceipts and PaymentAllocations under a serializable read transaction. Branch/currency boundaries and UTC timestamps are retained. No new tables or financial mutations are introduced. Original payment payloads distinguish receipt-time invoice collections from advances; later allocation events do not create new money. See [Daily report](daily-report.md).

## Day summary read model

Day summary reuses the Daily report financial reader and combines branch-wide completed Appointment start dates with active Expenses by SpentOn/currency in one shared serializable read transaction. Distinct clients across the range and first known completed visits define the client rows. It adds no schema or ledger writes. See [Day summary](day-summary.md).

## Billing report read model

Billing report reads saved Invoices/InvoiceLines and PaymentAllocations/PaymentReceipts in a serializable transaction. It filters whole invoices by issue date and same-line service/recorded-provider matches, then reports current valid allocations and issued-only totals. Provider labels are snapshots, not reconstructed employee IDs; issuing-user identity is unavailable. No new schema or ledger writes are added. See [Billing report](billing-report.md).

## Service provider report read model

Reads Completed AppointmentItems and their saved ProviderId/ServiceId snapshots, Appointment.ClientId and explicit Enquiry.ClientId relationships in a serializable snapshot. Item-local start dates define rows; prices retain decimal(19,4). Employee/client contact metadata is current. No earned commission/currency history is invented and no schema is added. See [service-provider-report.md](service-provider-report.md).

## Received pending payments read model

Reads original direct PaymentAllocations with PaymentReceipts and Invoices, using the original request/payload evidence shared with Daily report. Earlier branch-local invoice issue dates define later collections; receipt timestamps filter the cohort. Saved client/contact, receipt corrections and allocation releases remain separate. No schema or mutation endpoint is added. See [received-pending-payments.md](received-pending-payments.md).

## History report read model

History joins Appointments/AppointmentItems/Clients to invoices only by explicit AppointmentId. It reuses Billing report current allocation calculations and retains separately grouped invoice currencies. Client advance history reads receipt cohorts and allocation/release records, not a new wallet ledger. No schema is added; exact appointment deep links use existing authorization/lifecycle routes. See [history-report.md](history-report.md).
