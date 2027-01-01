# Salon Management

A standalone salon workspace built with **React JavaScript** and **ASP.NET Core 11**. Phase 3 adds service invoices, payments, advances and outstanding dues to the persistent service/team/client/enquiry/appointment/calendar workspace. Identity login and branch permissions remain shared. Add & Manage now contains Expenses and Services. Expenses supports: add/edit, filters, Excel-compatible/CSV/JSON exports, and previewed legacy report imports. The dedicated [Clients workspace](docs/clients.md) adds 60/120-day segmentation, profile management, autocomplete filters, and reviewed XLSX/CSV/JSON migration. The [Stocks workspace](docs/stocks.md) adds available/expired lots, reviewed opening imports, report/migration exports, stock history and product invoice deductions/void reversals. The [Product list](docs/products.md) adds MRP, volume/unit, barcode and rewards fields, archive/restore, and reviewed catalogue imports/exports. [Add stock](docs/purchasing.md) records vendor purchases, lot/expiry prices, discounts/tax/shipping and paid/due/credit snapshots with atomic stock history. [Vendors](docs/vendors.md) adds profile CRUD, recovery, search/pagination, reviewed imports/exports and linked stock-purchase history. [Product consumption](docs/consumption.md) links provider usage to current stock with packs/content quantities, corrections/cancellations, filtered history and reviewed stock-deducting imports/exports. [Daily report](docs/daily-report.md) adds date/currency filters, invoice/receipt/advance reconciliation, source-document links and XLSX/CSV/JSON exports. [Day summary](docs/day-summary.md) adds the screenshot’s 23 summary rows, completed-visit/new-client counts, expenses, search/sort/pagination and matching-range exports. [Billing report](docs/billing-report.md) adds invoice-date/service/provider filters, saved item/payment links, current balances and matching-range exports. Later vendor payments/credit allocation, loyalty and additional reports remain planned.

## Prerequisites

- .NET SDK **11.0.101** (pinned in `global.json`). For IDE builds, use **Visual Studio 2026 18.12+** with ASP.NET and web development. See [SDK resolution troubleshooting](docs/development-setup.md) and `scripts/check-dotnet.ps1`.
- Node.js **22.12+**; Node 24 is recommended. npm is required.
- No database service needed for local Development: SQLite creates `backend/SalonManagement.Api/App_Data/salon-development.db` automatically.
- Deployment target: SQL Server, with migration script under `docs/schema`.

## Run locally

From the repository root, restore and start the backend:

```powershell
dotnet restore SalonManagement.slnx
dotnet run --project backend/SalonManagement.Api --launch-profile http
```

In a second terminal:

```powershell
cd frontend
npm ci
npm run dev
```

Open **http://localhost:5173**. Vite binds to loopback and forwards `/api` to **http://localhost:5080**. The browser uses same-origin cookies; no CORS setup is needed. Use the frontend address, not the API address, for sign-in. To use a different API port, set `API_PROXY_TARGET` before starting Vite and configure the API URL accordingly.

### Synthetic Development accounts

| Email or username | Password | Branches |
|---|---|---|
| owner@salon.local | LocalDemo!2026 | Central Studio and Riverside Studio |
| reception@salon.local | LocalDemo!2026 | Central Studio only |
| admin | Admin@123 | Central Studio and Riverside Studio (Owner) |

These are new project fixtures, not imported accounts. Seeding is allowed **only in Development** and only when `DevelopmentSeed:Enabled=true`. Override the seed password with `DevelopmentSeed__Password` **before the first run**. The admin account uses the explicitly requested demo password above; the general seed-password override applies to the email-based fixtures. Seeding does not reset an existing password. Never enable demo seeding or deploy these accounts as real users.

Sign in → select a branch → maintain services and providers → create a client or convert an enquiry → book an appointment → view it on the calendar. Change branch from the header; records are isolated to that branch. The owner can maintain catalogue/team records; the receptionist can read them and manage clients, enquiries and bookings. Synthetic starter services, team members and a client are created in each Development branch.

Existing Phase 1/2 SQLite data upgrades in place through provider-specific migrations. Back it up before upgrade; do not delete it. See [Phase 2 scheduling](docs/phase-2.md) and [Phase 3 billing, API and calculation rules](docs/phase-3.md).

Open Billing -> save a service invoice draft -> review and issue -> receive partial/split payments or apply an advance. Tax defaults to 0% with an explicit per-invoice rate. Owner can correct invoices/receipts with a retained reason/history. See the Phase 3 document before deployment.

## Verify

```powershell
dotnet test SalonManagement.slnx
cd frontend
npm ci
npm test
npm run build
```

API tests use fresh disposable SQLite databases. They exercise real HTTP middleware, Identity, cookies, CSRF, session revocation, branch permissions and persistence. Frontend tests exercise login/branch/session flows, operational forms, invoice issue/collection, advances, printing and correction permissions. Integration tests cover balances, snapshots, rounding, idempotency and competing collections/allocations. SQL Server application is a separate deployment verification.

## Serve the built frontend from .NET

```powershell
# From the repository root; builds and copies local static assets.
./scripts/build-web.ps1
dotnet run --project backend/SalonManagement.Api --launch-profile http
```

Then open **http://localhost:5080**. For deployment, run the same frontend-copy step before `dotnet publish`; publish defaults to Production and requires deployment configuration below. The generated `wwwroot` files are ignored by Git.

## SQL Server configuration and migrations

```powershell
dotnet tool restore
# Set a real server connection string in this terminal, not in tracked files.
$env:SALON_MIGRATION_CONNECTION = '<your SQL Server connection string>'
dotnet ef database update --project backend/SalonManagement.Api
```

The design-time factory defaults to SQL Server. Alternatively have a deployment administrator apply the reviewed idempotent script at `docs/schema/phase-3-sqlserver.sql` (includes the Phase 1 baseline). To regenerate it:

```powershell
dotnet ef migrations script --idempotent --project backend/SalonManagement.Api --output docs/schema/phase-3-sqlserver.sql
```

For runtime set `Database__Provider=SqlServer`, `ConnectionStrings__Salon` to the deployed database, `AllowedHosts` to your host names, and `ASPNETCORE_ENVIRONMENT=Production`. Provision the owner, roles, branch records and assignments through a controlled process; this foundation intentionally has no anonymous registration or production seed endpoint. Production startup never applies migrations. Configure HTTPS, reverse proxy handling and persistent Data Protection keys before rollout.

To test SQL Server locally with the Development launch profile, override `Database__Provider` and `ConnectionStrings__Salon`; disable development fixtures with `DevelopmentSeed__Enabled=false` unless the database is explicitly disposable. SQL Server is not required for local Development startup.

## Repository

```text
backend/
  SalonManagement.Api/             HTTP/auth composition, SQL Server migrations
  SalonManagement.Application/     Contracts and role names
  SalonManagement.Domain/          Core entities
  SalonManagement.Infrastructure/  EF Core, Identity, synthetic development fixtures
  SalonManagement.SqliteMigrations/ Development SQLite migration history
frontend/                         React JS, local SVG/CSS, Vite, UI tests
tests/SalonManagement.Api.Tests/   HTTP integration tests
docs/                             Functionality, design, architecture, plan, verification
scripts/                          Build helper
```

Start with [functionality matrix](docs/functionality-matrix.md), [database design](docs/database-design.md), [architecture/API](docs/architecture.md), and [delivery plan](docs/implementation-plan.md).

Phase 3 details are in [billing scope and API](docs/phase-3.md), with [billing design guidance](design-system/salon-workspace/pages/billing.md). Phase 2 details are in [operations scope and API](docs/phase-2.md). Design follows the user-requested UI UX Pro Max guidance with [local implementation overrides](design-system/salon-workspace/pages/operations.md).

No source-site URLs, images, fonts, accounts or external application calls are used. All demo content is synthetic. The application is independently hosted; it does not proxy another business's website.

Expense functionality and file limits are documented in [Expenses](docs/expenses.md). The project-wide migration requirement is recorded in [Export/import contract](docs/data-migration.md). Billing changes are deferred.

Services now includes the inline form, category modal, recoverable deletion/restore, filters/sorting, and native XLSX/CSV/JSON migration workflows. See [Services](docs/services.md).

### Packages catalogue

Add & Manage → Packages supports service bundles, quantities, unit prices, duration/fixed validity, worth/savings, search/sort/paging and recoverable delete/restore. See [packages.md](docs/packages.md). Client package purchases/redemptions and billing integration remain planned.

### Administration menus

Coupon, Membership, Service Reminder, Employee Salary, Service Provider, Branches and Software settings are implemented under Add & Manage. This includes catalogues, manual salary history/exports, protected provider files and commission rules, limited provider accounts, branch contacts/hours/logos, reminder preferences, point-conversion settings and booking-aware holidays. See [add-and-manage.md](docs/add-and-manage.md) for API/field coverage and explicit billing/messaging boundaries.

Reports now includes [Service provider report](docs/service-provider-report.md): completed appointment services, saved price/provider snapshots, exact client/enquiry links, date/provider/type filters, search/sort/pagination and XLSX/CSV/JSON exports. Commission remains unavailable until an earned ledger exists.

[Received pending payments](docs/received-pending-payments.md) adds the later-collection register with optional collection dates/currency/status, search/sort/pagination, all-page XLSX/CSV/JSON export and exact invoice/receipt correction links.

[History report](docs/history-report.md) adds appointment, billing and explicitly labelled client advance views with dates, search/sort/pagination, XLSX/CSV/JSON exports and exact appointment/invoice/receipt links.
