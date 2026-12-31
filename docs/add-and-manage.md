# Add & Manage administration

The screenshot-driven delivery adds Coupon, Membership, Service Reminder, Employee Salary, Service Provider, Branches and Software settings after Expenses, Services and Packages. React screens use the established UI UX Pro Max adaptation, local system fonts/Lucide icons, same-origin APIs and protected local uploads. Screenshot contents are reference data; no original-site assets, URLs, credentials, employee records or contact information were copied.

## Functionality matrix

| Menu | Implemented fields and actions | Persistence and limits |
|---|---|---|
| Coupon | Code, discount, percent/fixed type, minimum bill, maximum discount cap, coupons per user, valid-until date, reward points; add/edit/search/sort/paging; recoverable delete/restore | Branch-unique uppercase code, four-decimal prices; percent 0–100; a cap of 0 means no discount. Retain expired definitions for history. |
| Membership | Name, price, purchase duration, purchase reward points, service/product/package discounts with independent types, points multiplier, minimum earned points, AND/OR condition and minimum billed amount; add/edit/search/sort/paging; recoverable delete/restore | Unique normalized name per branch, 1–3,650 days, multiplier 1–10. Definition only; no automatic eligibility or purchase ledger yet. |
| Service Reminder | Service autocomplete, interval days, message with `{name}` and `{salon_name}`; add/edit; independent searchable/sortable/paged active/inactive tables; activate/inactivate; due preview | One rule per branch/service, 1–3,650 days, message up to 2,000 characters. Preview derives due dates from each client's latest completed service in the branch timezone. |
| Employee Salary | Branch-local date, Provider/Staff type, employee autocomplete, Salary/Advance/Bonus/Deduction type, amount and comments; history search/sort/paging, type/date filters, full-filter totals, delete/restore; native XLSX and JSON export | Recorded ledger, not a money transfer or payroll calculation. Positive two-decimal amounts; deductions subtract from totals. Actor is audited and employee name/type are retained snapshots. Request IDs prevent duplicate submissions and reject changed retries. |
| Service Provider | Reuses existing Employee IDs and scheduling: name/code, global service/product commission rates, birth date, working hours/days, monthly salary, provider type, phone/email, emergency contacts, address, gender, join date, attendance ID; add/edit, active/inactive lists, search/sort/paging, export | Private fields are Owner-only and excluded from operational employee responses. Existing employee forms retain advanced profile data when omitted. Future bookings constrain inactivation/hours changes. |
| Provider tools | Service-specific commission overrides with a default-rate fallback; protected photo/ID upload and download; optional provider account creation | Overrides configure rates rather than calculate earnings. Photos PNG/JPEG ≤2 MB; ID PNG/JPEG/PDF ≤5 MB; content signatures checked. Blobs are stored in the database and never served from public wwwroot. |
| Branches | Only assigned branches; names, logo, phone/email/website/GST, hours and selected/available status; search/sort/paging; edit the selected branch and upload a local logo | No implicit access grants, currency/timezone change, branch creation or activation change. Website is stored contact text, not fetched. Reducing working hours cannot invalidate future appointments. Reload updates session-cached branch display names. |
| Software settings | Master reminder switch, birthday/anniversary/appointment/pending-payment/package-expiry preferences; points-to-price conversion and redemption cap; add/remove holiday dates and descriptions; independent saves | Versioned per branch. Holiday dates are unique; new appointments cannot be booked on closed dates. Reschedule/cancel future appointments before adding their date as a holiday. |

Catalogue lists support page sizes 10/25/50/100. Large collections use server-backed autocomplete; short fixed sets use dropdowns. Salary and provider downloads offer explicit current-filter versus all-branch scope, independent of UI pagination, with a 5,000-row limit rather than silent truncation. Generic catalogue numeric sorting loads at most 10,000 matching records for consistent SQLite/SQL Server decimal ordering; larger sets require narrower filters.

## Account and data boundaries

The new administration routes require Owner plus a current authorized branch and CSRF on mutations. Receptionists retain the existing public operational employee/service workflow; they cannot read salary, emergency contacts, documents, commission rules or settings. Uploaded content is protected by the same branch authorization as its provider.

Create account is optional and separate from profile save. It creates an ASP.NET Identity **ServiceProvider** role account with hashed password and only the current branch assignment. The username is retained; the sign-in form uses the email address. The dedicated provider portal exposes only that provider's appointment service/client name/times/status. Provider accounts cannot access operational client lists, billing or administration. Inactivating the linked employee revokes sessions and blocks new sign-in. There is no role selection/escalation control in this flow.

Commission and file changes advance the employee version. Stale edits are rejected, and the shared branch write lock coordinates profiles, salaries, settings and appointments. Audit events record changes. Delete/restore retains salary and catalogue records; commission removal switches back to the default rule.

Files are size/type/signature checked and delivered as attachments with declared content type. SVG/HTML/executables are unsupported. This is not a malware-scanning or encrypted-document-vault implementation; production storage/retention/backup policies remain deployment work. No credentials or document bytes appear in spreadsheet exports. Salary JSON includes implemented salary fields/IDs; provider JSON includes profile definitions and service override IDs. Files remain separately downloadable under Owner authorization; Identity users are not migrated by these exports.

## Explicit integration boundaries

- Coupons and memberships are complete editable **definitions**. Applying benefits to invoices, per-client coupon redemption limits, membership purchases/renewals, points accrual/redemption and stacking remain part of the user-deferred billing work. The UI labels this boundary.
- Reminder definitions and automatic-reminder switches persist, and due preview works. No messaging transport, scheduler, consent database, retry/outbox or delivery tracking is configured. Saving or previewing sends no SMS/email. Birthday, anniversary, dues and package-expiry toggles are stored preferences for that future integration.
- Salary is manual history. It does not calculate statutory payroll, create bank transfers or automatically duplicate entries as Expenses. Commission tools configure global/item rates; earnings and payout reconciliation are later work.
- Branches shows assigned branches only. Tenant/branch provisioning and user-access administration are separate future flows.

## API map

Owner branch routes are under `/api/operations/manage`:

| Route | Supported methods/actions |
|---|---|
| `/coupons`, `/memberships`, `/reminders` | GET paged/filter/sort; POST create; PUT `/{id}` edit; POST `/{id}/delete|restore` (reminders use inactive/activate) with version |
| `/reminders/due?asOf=yyyy-MM-dd` | GET rendered due preview, deliveryConfigured=false |
| `/salaries` | GET q/active/employeeId/kind/salaryType/from/to/sort/descending/page/pageSize; POST salary entry with requestId |
| `/salaries/{id}/delete|restore` | POST `{version}` |
| `/salaries/export?format=xlsx|json` | GET all matching business filters |
| `/providers` and `/providers/{id}` | GET Owner profile list/detail; list q/active/sort/descending/page/pageSize |
| `/providers/export?format=xlsx|json` | GET q/active export |
| `/providers/{id}/commissions` | GET rules; PUT `{serviceId,percent,version}`; POST `/{serviceId}/remove` with version |
| `/providers/{id}/documents` | GET metadata; GET/POST `/{Photo|Id}` (upload `{fileName,contentType,content:base64,version}`) |
| `/providers/{id}/account` | POST `{email,username,password,confirmPassword,version}` |
| `/branches` | GET assigned branch details |
| `/branch` | PUT selected branch contact/profile/hours and version |
| `/branch/logo` | GET protected logo; POST local-file body and branch version |
| `/settings` | GET settings/defaults, holidays and delivery status |
| `/settings/reminders`, `/settings/rewards`, `/settings/holidays` | PUT section fields plus current version; holidays replaces the submitted list atomically |

Provider creation/edit retains `/api/operations/employees` POST/PUT, with an optional nested `profile` object for advanced Owner fields. An omitted profile preserves existing values. Operational GET employee endpoints return public fields only. `/api/operations/my-schedule` is available to a linked active provider with an inclusive from/to range of at most 93 days.

## Schema, upgrade and migration

New tables: `Coupons`, `Memberships`, `ServiceReminders`, `SalaryEntries`, `BranchSettings`, `BranchHolidays`, `ProviderCommissions`, `ProviderDocuments`. Employee adds profile/account fields; Branch adds profile version/contact/hours/logo. Composite foreign keys enforce same-branch provider/service references.

Both providers have `ManagementModules` and `ManagementBranchDefaults` migrations. The latter initializes older zero/zero branch hours to 08:00–20:00 and blank salon labels to the local workspace label while retaining valid operator values. This matters because C# property initializers do not populate added columns in old database rows. Upgrade tests cover existing databases as well as clean creation.

The ignored local database was backed up to `App_Data/salon-development.pre-management-backup.db` before migration. `schema/management-sqlserver.sql` is an idempotent deployment script. SQL Server generation/model checks passed; live server migration and concurrency verification are still required.

No populated source exports were provided for these seven modules. Their legacy import adapters remain planned, following data-migration.md. Do not infer missing IDs, credentials, historical employee mappings, message consent or client membership balances from screenshots. Reconcile sources and relationships in staging before production import.

## Verification

See verification.md for final suite counts and live evidence. Tests cover full-field catalogue persistence, validation and stale versions; state recovery; completed-visit rendering; salary replay/conflicting retries/filter totals/exports; branch isolation and Owner permissions; profile privacy; protected files and commission overrides; provider login isolation/inactivation; independent settings saves; holiday and working-hour conflicts; legacy database defaults; UI payloads, autocomplete, errors, exports and account portal.
