# Phase 2 verification

Verified locally on 28 December 2026 using .NET SDK 11.0.101, Node 24.24.0, React 19.3.1 and Vite 8.4.6.

## Automated results

| Check | Result |
|---|---|
| Backend Release build and integration suite | **25 passed**, 0 failed: 13 foundation tests and 12 operational tests. |
| Frontend Vitest / Testing Library suite | **15 passed**, 0 failed: 5 foundation tests and 10 operational tests. |
| Vite production build | Passed; local CSS/JS assets emitted. |
| .NET Release publish with built frontend | Passed; output in ignored `artifacts/publish`. |
| SQL Server migration generation | Phase 2 migrations and idempotent schema script generated. |
| EF pending-model checks | No pending model changes for SQL Server or SQLite. |
| Reference-site dependency scan | No original-site domain, image path or supplied reference password found in application sources. |

Backend tests use isolated SQLite databases and real HTTP/Identity middleware. Foundation coverage includes CSRF, login/lockout, selection requirements, assigned branch checks, session expiration/revocation, logout replay, disabled users and security stamps. Operational coverage includes persisted master/client records, branch isolation and role permissions, validation and stale versions, enquiry conversion/history, calendar UTC boundaries, provider/client overlap, adjacent bookings, cancellation, simultaneous reservation requests, working hours, lifecycle restrictions, idempotent requests, immutable service snapshots, pending rescheduling and preservation after rejected edits. A Phase 1 database migration test checks preserved branch data.

Frontend tests cover login/branch/session flows, planned-module labels, client create/edit, service/category and staff forms, stale errors, enquiry conversion/book shortcut, booking availability and offset conversion, calendar views/provider filtering, role restrictions, shortcut cleanup and DST conversion.

## Live browser checks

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
- The local Phase 1 database was backed up before its additive migration. Take a separate backup before migrating another database.
- CI configuration exists, but no remote GitHub Actions run was triggered. Changes remain local and uncommitted; nothing was pushed or deployed externally.
- Billing, payments, stock, payroll, reports, public booking and user/branch administration remain future scope. See the functionality matrix for partial and planned functionality.
