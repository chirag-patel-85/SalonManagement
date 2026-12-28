# Phase 2 — Salon operations

This release implements branch-scoped services/categories, staff/providers, clients, enquiries, appointment scheduling and the calendar. It builds on Phase 1 authentication, CSRF protection, session revocation and branch selection. All application artwork, icons, CSS and fonts remain local; there is no dependency on another salon website.

## Working screens

| Screen | Available behavior |
|---|---|
| Overview | Live counts for today's appointments, active clients and enquiries due; today's bookings and links into operational screens. |
| Services | Search, pagination, category, code, duration, price/member price, reward metadata, audience, public-visibility metadata, edit and archive/reactivate. Categories have a separate tab. |
| Staff & providers | Provider/staff type, code/contact, department/speciality, working hours, working days, joining date, edit and archive/reactivate. These are employee records, not new login accounts. |
| Clients | Search and pagination, profile/contact, source, gender, dates, notes, archive/reactivate; related appointment/enquiry history and Book shortcut. |
| Enquiries | Contact/subject, lead temperature/status/source, follow-up date, representative, notes, edit, filters and atomic conversion to an existing/new client. Conversion offers a direct booking shortcut. |
| Appointments | Searchable client picker, multiple services/providers/start times, availability check, service estimate, create, view, pending-only reschedule, check in, complete and cancel. |
| Calendar | List/day/week/month, previous/next/today/date controls, provider/status filters, provider columns for day view, service event cards and appointment detail/actions. |

The requested operational scope is implemented. Imports/exports, client segmentation, public customer booking, login-user administration/invitations, employee documents, advanced availability exceptions/holidays, billing/advances, payroll and notifications are **not** implemented in this change and remain explicit later work. An employee profile does not grant application access.

## Permissions

All operational endpoints require a live session, a selected active branch and current assignment to that branch. The server resolves the branch from the session; payloads cannot choose a different BranchId.

- **Owner:** read/write service categories, services and employees; read/write clients, enquiries and appointments.
- **Receptionist:** read catalogue/team; read/write clients, enquiries and appointments.
- No global owner bypass for branch assignments. Cross-branch IDs are rejected as 404; absent selection is 409; revoked branch access is 403.
- Mutations require the Phase 1 CSRF token. Updates require the record's `version` GUID. Stale writes return 409. Hard deletion is deliberately absent; master data can be archived/reactivated.

## API contract

Prefix: `/api/operations`.

| Method / route | Purpose |
|---|---|
| GET /summary | Branch-local today counts and the first 20 appointments. |
| GET /lookups | Branch categories/services/employees for forms; maximum 1,000 of each, including archived records for existing references. |
| GET /categories | Branch category list. |
| POST /categories; PUT /categories/{id} | Owner create/update/archive/reactivate. |
| GET /services; GET /services/{id} | Search/list and detail. |
| POST /services; PUT /services/{id} | Owner create/update/archive/reactivate. |
| GET /employees; GET /employees/{id} | Staff/provider list and detail. |
| POST /employees; PUT /employees/{id} | Owner profile and availability maintenance. |
| GET /clients; GET /clients/{id} | Search/list and profile. |
| POST /clients; PUT /clients/{id} | Create/update/archive/reactivate. |
| GET /clients/{id}/history | Latest 100 appointments and 100 linked enquiries. |
| GET /enquiries; GET /enquiries/{id} | Filtered follow-up register and detail. |
| POST /enquiries; PUT /enquiries/{id} | Create/update. |
| POST /enquiries/{id}/convert | `{ "version": "guid" }`; returns linked client and converted enquiry. |
| GET /appointments; GET /calendar | Same appointment projection with date/provider/status/client-name filters. |
| GET /appointments/{id} | Booking, item snapshots and current version. |
| POST /appointments; PUT /appointments/{id} | Create or reschedule a pending appointment. |
| POST /appointments/check?excludeId={optional-id} | Validate availability without reserving; excludes the current booking when editing. |
| POST /appointments/{id}/status | `{ "status": "CheckedIn", "version": "guid" }`. |

List responses for services, employees, clients and enquiries are `{items,total,page,pageSize}`. Query `q`, positive `page` and `pageSize` from 1–100. Services/clients support `active`; employees support `kind` and `active`; enquiries support `status`, `temperature`, `followUpFrom` and `followUpTo` (inclusive dates). Categories are a simple list. Clients are searched server-side in the appointment picker, so selection is not limited to the first directory page.

Calendar query: `from=2030-01-07&to=2030-01-08` means one branch-local day, **end exclusive**. Ranges must be 1–93 days. `providerId`, `status` and `q` are optional. The result is `{from,to,timeZoneId,items,total}` with at most 2,000 appointments; narrow a larger range instead of silently truncating it. The UI displays one service event per booking item, while totals count distinct appointments.

### Appointment example

```json
{
  "clientId": "<branch client GUID>",
  "requestId": "<new GUID for this creation attempt>",
  "source": "Phone",
  "notes": "Consultation before styling",
  "items": [
    {
      "serviceId": "<branch service GUID>",
      "providerId": "<branch provider GUID>",
      "startsAt": "2030-01-07T10:00:00+05:30"
    }
  ]
}
```

Updates retain the original requestId and include the current version. A repeated create request with the same ID and matching content returns its original booking; different content with that ID returns 409. Prices/durations/end times are calculated on the server and saved on each appointment item. Existing booking estimates remain unchanged when service names/prices/durations change. Editing a pending booking deliberately takes fresh service snapshots.

## Scheduling rules chosen for this release

1. Provider must be active, belong to the current branch and have type Provider. All active providers can perform all active branch services; speciality text is descriptive, not a capability constraint.
2. Provider working hours are a single same-day interval with ISO working days Monday=1 through Sunday=7. Overnight shifts, breaks, leave and holiday exceptions are later scope. End time must fit the working interval.
3. Intervals are half-open: `[start,end)`. Adjacent bookings are allowed. Overlapping provider bookings or simultaneous services for the same client are rejected, including across separate appointments. All items in one appointment must share the same branch-local day.
4. Cancelled bookings release availability. Completed bookings preserve occupied historical slots. Transitions: Pending → CheckedIn or Cancelled; CheckedIn → Completed or Cancelled. Final states cannot be reopened. Billed status belongs to the billing phase.
5. Only Pending bookings can be edited/rescheduled. Provider availability cannot change in a way that invalidates uncancelled future bookings; reschedule/cancel them first.
6. Every booking create/edit/status change and provider update starts a serializable database transaction and updates `Branches.ScheduleRevision` to acquire a branch write lock. Conflicts are checked after that lock. The mechanism works across application instances, not just in process memory. SQLite busy / SQL Server deadlock conflicts return a retryable 409 rather than allowing double booking.
7. UTC is stored. The API accepts explicit-offset times; the UI converts using the branch IANA time zone rather than the browser's time zone. Invalid DST wall times are rejected in the picker. Default branches use Asia/Kolkata. For repeated DST hours, the UI uses its deterministic Intl conversion; use explicit-offset API input if a specific repeated-hour occurrence matters.
8. Estimates are service totals only. No taxes, discount settlement, rewards redemption, advance or payment is posted in Phase 2. Member/reward fields are catalogue metadata for later phases.

Client phone uniqueness is per branch after removing allowed formatting and retaining 7–15 digits. Country codes are not guessed: `+91...` and a local number without `91` are distinct. An archived matching phone cannot be duplicated; reactivate its existing client. Enquiry conversion reuses a linked/matching client, otherwise creates one, and commits client/status/link atomically. Converted enquiries retain their client link.

## Database upgrade

- SQL Server keeps its existing API migration assembly and adds Phase2Operations plus explicit application-key metadata. Apply the reviewed idempotent `docs/schema/phase-2-sqlserver.sql` or EF update using the SQL Server design-time factory.
- SQLite now has a separate `SalonManagement.SqliteMigrations` assembly, with the Phase 1 baseline followed by Phase 2 migrations. Fresh Development databases use migrations rather than EnsureCreated.
- Existing Phase 1 Development databases without EF history are recognized by their known Identity/branch/session tables and absence of the new schedule column. The upgrader adopts the baseline history and applies additive migrations without deleting data. Unrecognized schemas stop with a clear error.
- A backup of the existing local development database was saved under ignored `App_Data` before the live upgrade. Make your own backup before applying upgrades to another database. Never delete the database just to start Phase 2.
- Production startup still neither seeds nor migrates automatically. SQLite remains Development/Testing only. Actual SQL Server migration execution requires a configured SQL Server and is not proved by SQLite tests.

## Design reference

The user-requested [UI UX Pro Max skill](https://github.com/nextlevelbuilder/ui-ux-pro-max-skill) informed the app shell, tables, form feedback, responsive controls and contrast pass. Generated recommendations are in `design-system/salon-workspace/MASTER.md`; the implemented local-font/warm-palette override is in `design-system/salon-workspace/pages/operations.md`. The third-party search data lives only in ignored artifacts and is not loaded by the application.
