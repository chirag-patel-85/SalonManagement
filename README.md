# Salon Management

A standalone salon workspace built with **React JavaScript** and **ASP.NET Core 11**. Phase 2 adds persistent services/categories, staff/providers, clients, enquiries, appointments and a list/day/week/month calendar to the Identity login and branch foundation. Later billing, inventory, loyalty and reporting modules remain clearly marked as planned.

## Prerequisites

- .NET SDK **11.0.101** (pinned in `global.json`).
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

| Email | Password | Branches |
|---|---|---|
| owner@salon.local | LocalDemo!2026 | Central Studio and Riverside Studio |
| reception@salon.local | LocalDemo!2026 | Central Studio only |

These are new project fixtures, not imported accounts. Seeding is allowed **only in Development** and only when `DevelopmentSeed:Enabled=true`. Override the seed password with `DevelopmentSeed__Password` **before the first run**. Seeding does not reset an existing password. Never enable demo seeding or deploy these accounts as real users.

Sign in → select a branch → maintain services and providers → create a client or convert an enquiry → book an appointment → view it on the calendar. Change branch from the header; records are isolated to that branch. The owner can maintain catalogue/team records; the receptionist can read them and manage clients, enquiries and bookings. Synthetic starter services, team members and a client are created in each Development branch.

Existing Phase 1 SQLite data upgrades in place through provider-specific migrations. Back it up before upgrade; do not delete it. See [Phase 2 scope, API and scheduling rules](docs/phase-2.md).

## Verify

```powershell
dotnet test SalonManagement.slnx
cd frontend
npm ci
npm test
npm run build
```

API tests use fresh disposable SQLite databases. They exercise real HTTP middleware, Identity, cookies, CSRF, session revocation, branch permissions and persistence. Frontend tests exercise forms, login failure, selection/switch/logout, reload restoration, session expiry and planned-module messaging. SQL Server application is a separate deployment verification.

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

The design-time factory defaults to SQL Server. Alternatively have a deployment administrator apply the reviewed idempotent script at `docs/schema/phase-2-sqlserver.sql` (includes the Phase 1 baseline). To regenerate it:

```powershell
dotnet ef migrations script --idempotent --project backend/SalonManagement.Api --output docs/schema/phase-2-sqlserver.sql
```

For runtime set `Database__Provider=SqlServer`, `ConnectionStrings__Salon` to the deployed database, `AllowedHosts` to your host names, and `ASPNETCORE_ENVIRONMENT=Production`. Provision the owner, roles, branch records and assignments through a controlled process; this foundation intentionally has no anonymous registration or production seed endpoint. Production startup never applies migrations. Configure HTTPS, reverse proxy handling and persistent Data Protection keys before rollout.

To test SQL Server locally with the Development launch profile, override `Database__Provider` and `ConnectionStrings__Salon`; disable development fixtures with `DevelopmentSeed__Enabled=false` unless the database is explicitly disposable. SQL Server is not required for Phase 1 local startup.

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

Phase 2 details are in [operations scope and API](docs/phase-2.md). Design follows the user-requested UI UX Pro Max guidance with [local implementation overrides](design-system/salon-workspace/pages/operations.md).

No source-site URLs, images, fonts, accounts or external application calls are used. All demo content is synthetic. The application is independently hosted; it does not proxy another business's website.
