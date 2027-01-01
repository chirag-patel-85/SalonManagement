# Service provider report

Reports → Service provider report uses **completed appointment services**, as requested. Each row is one saved AppointmentItem, linked by ProviderId and Appointment.ClientId. It supports inclusive date filters, provider autocomplete, item type, search, sorting, pagination and XLSX/CSV/JSON export. All assets and document links are local.

## Source and amounts

Dates use the saved item start in the selected branch timezone, not parent appointment creation/start or invoice dates. Only currently Completed appointments with an item start no later than generation time are included. Later status/schedule corrections can restate this operational report; no completion-event ledger exists. Today is the default; ranges support 1–366 days from 1900 through branch today.

Price is the appointment-item estimate saved at booking, retained to four decimals. It is not billed revenue or payment collection. Provider/service labels are saved item snapshots. Current provider name/code/contact and client details are labelled current; renames and archival do not break IDs or remove historical rows. Appointments have no saved currency: the current branch currency is only a display label. No historical currency assignment, conversion or reconciliation with invoices is inferred.

Commission is **Unavailable**. Current provider commission settings are configuration, not proof of earned historical commission. The footer totals saved prices across all matching pages and reports distinct clients/enquiries without duplicating a service for each enquiry. Product, Package and Membership types return no rows because completed appointment items record services only.

## Client and enquiry links

A client link opens the exact saved client profile, including archived clients. Enquiry links open a read-only detail dialog, with a link back to its explicit saved client. Closing either dialog clears the URL shortcut; profile editing closes the read view first. Missing or inaccessible records show the API error.

Related enquiries share the appointment's explicit ClientId. They are not restricted by service dates and may have a different representative. They are related client enquiries, not attributed provider work. Similar names/phones never establish a link. Multiple linked enquiries do not multiply rows/prices. Search includes provider saved/current names, code/contact, saved service label, client name/contact, price and related enquiry subject/status.

## Filters, exports and access

Provider autocomplete searches current name/code/phone and saved historical provider labels; archived providers and providers retained in completed history remain available. Item types and formats are short selects. Filter applies draft dates/provider/type; search, sort and page size update the current applied scope. Clear resets today and all filters. Last 7 days and Refresh are available. Export uses applied filters and all matching rows, independently of pagination or unsubmitted filter edits.

| Endpoint | Behavior |
|---|---|
| GET `/api/reports/service-providers` | `from`, `to`, `providerId`, `type=All`, `q`, `sort=date`, `descending=true`, `page`, `pageSize`; rows and all-match totals |
| GET `/api/reports/service-providers/providers` | Branch-scoped searchable/paged provider autocomplete |
| GET `/api/reports/service-providers/providers/{id}` | Safe provider identity/contact for an existing selection |
| GET `/api/reports/service-providers/export` | Same filters plus `format=xlsx/csv/json`; all matching pages |

All report routes require Owner and an assigned selected branch. Client/enquiry detail routes retain their existing branch permissions. Each report reads in a serializable transaction. No schema change or business-data writes are required; exports write the normal audit event only.

XLSX prices are numeric, with literal contacts/text and no formulas. CSV uses formula-safe encoding. Versioned JSON `salon.service-provider-report.v1` retains source IDs, UTC/local dates, provider/client relationships, nested enquiries, totals and definition notes. These are report snapshots, not transaction-import backups. Limits are 100,000 candidate completed services and 50,000 related enquiries per branch, 5,000 matching export rows and 5 MB. Narrow dates/provider/search if an export limit is reached; branches above interactive limits require a future server-side reporting job.

## Verification

Automated integration fixtures exercise completed-only status, local item dates across midnight, four-decimal snapshots, provider rename/archive, explicit client/enquiry linkage without phone matching, commission unavailability, type/search/sort/pagination/full export, literal XLSX/safe CSV/JSON identities and Owner/branch/input restrictions. UI tests cover autocomplete, scope/errors, source labels, exact links, precision, filters, search/sort/pages, export and deep links. See [verification.md](verification.md) for the final run and live checks.
