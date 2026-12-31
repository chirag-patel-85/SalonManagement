# Packages

Add & Manage → Packages implements the catalogue shown in the supplied screenshot, using the local React design system and branch-scoped .NET APIs. It shares the existing service catalogue.

## Functionality

- Owner creates and edits a package name, duration in days from purchase, a separate valid-until date and selling price.
- Add/remove multiple service rows. Category autocomplete optionally narrows service search; selecting a service fills its category and current unit price. Quantities and unit prices are editable.
- Worth = sum(quantity × unit price). Savings = worth − package price. Savings percentage = savings / worth × 100, rounded to two decimals; zero worth displays 0%. Negative savings are retained and explained.
- The management table provides name search, numeric/date/name sorting, page sizes 10/25/50/100, active/deleted status and current/expired date filters. View shows all service rows and totals. The valid-until date is inclusive, evaluated in the branch timezone.
- Delete is reversible. Restore retains the definition and requires its services/categories to be active. Names remain reserved within the branch, including deleted packages. Version tokens reject stale edits and state changes.
- Assigned reception users can browse and view details; mutations require Owner and CSRF protection. All queries and relationships enforce the selected authorized branch.

Duration and fixed validity are stored separately, without guessing purchase/redemption expiry precedence. This delivery implements catalogue definitions. Package sales, client entitlements, invoice package lines, redemption and expiry calculations on a purchase remain future work alongside the deferred billing changes.

## Data and rules

`ServicePackages` stores branch, name/normalized unique name, days, date, price, active state and version/timestamps. `PackageItems` stores ordered branch-safe links to the package and service, original category/service labels, quantity and unit price. Existing definitions retain their labels/prices when a source service changes. Editing a package refreshes snapshots from the selected active services and replaces its rows atomically. Existing transactions are unaffected because this module does not yet create package purchases.

Limits: names 120 characters, 1–3,650 days, 1–100 distinct service rows, quantity 1–1,000, nonnegative prices up to 1,000,000 with four decimal places. Past catalogue dates are permitted for historical data and clearly marked expired. A service may appear once; use quantity for repeated visits. The server recalculates every total and never accepts client-supplied totals.

Both SQL Server and SQLite have additive `PackageCatalogue` migrations. The local development database is backed up before applying the migration. The idempotent SQL Server script is in `schema/packages-sqlserver.sql`; live SQL Server execution remains a deployment check.

## APIs

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/operations/packages` | q, active, validity=all/current/expired, sort=name/durationDays/validUntil/price, descending, page, pageSize |
| GET | `/api/operations/packages/{id}` | Definition, ordered items, authoritative totals, expiry and version |
| POST | `/api/operations/packages` | Create `{name,durationDays,validUntil,price,items:[{serviceId,quantity,unitPrice}]}` |
| PUT | `/api/operations/packages/{id}` | Same fields plus version |
| POST | `/api/operations/packages/{id}/delete` | Recoverable delete `{version}` |
| POST | `/api/operations/packages/{id}/restore` | Restore `{version}` |

Mutations run under the shared branch database lock and record audit events. Package name uniqueness and composite foreign keys protect database persistence independently of the UI.

## Migration from the working site

The screenshot has no package export/import controls and no package report was supplied. This release does not infer a source file layout. Keep package catalogue migration in the migration plan: a populated export must identify packages and ordered service mappings, quantities, unit prices, selling prices, days and fixed validity. Service codes/source IDs are preferred over matching names. Preview conflicts and preserve original IDs/metadata before committing an eventual importer. Purchased client balances/redemptions require their own source data and reconciliation.

## Verification

Package integration tests cover persisted creation/details/edit replacement, decimal worth/savings, stale versions, recoverable deletion, source snapshots, restore dependencies, search/sort/pagination/expiry, invalid and duplicate rows/names, branch isolation, Owner/reception permissions, CSRF and zero/negative savings. UI tests cover autocomplete selection and payloads, totals, repeatable rows, edit errors, delete/restore, filters/sort and readonly detail access. Live verification results are recorded in verification.md.
