# Delivery plan

## Phase 1 — Foundation (delivered)

Deliverables: functionality matrix, initial full-domain data design, Identity/branch/session schema, SQL Server migration and schema script, working local database fixtures, responsive React sign-in/branch/workspace shell, API contract, automated tests, setup and CI.

Acceptance: see the Phase 1 contract in [functionality-matrix.md](functionality-matrix.md). Release verification evidence is recorded in [verification.md](verification.md).

## Operational releases and remaining phases

Phase 2 operational scope (services, staff/providers, clients, enquiries, appointments and calendar) is implemented; see [phase-2.md](phase-2.md). Public booking and login-user administration from the broader roadmap remain explicit follow-on decisions, outside the requested operational release.

| Phase | Scope | Exit condition |
|---|---|---|
| 2 | Master data, roles/user administration, clients, enquiries, appointments and calendar | A controlled lead-to-booking flow with schedule/branch permissions and reload persistence; clarify public booking scope. |
| 3 | Service billing, explicit tax, invoices, payments, advances, dues and corrections - delivered core | Tested totals, snapshots, idempotency, concurrency and retained history; see phase-3.md. Coupons, credit notes, gateway refunds and delivery remain planned. |
| 4 | Expenses delivered as first Add & Manage item; products, vendors, receipts, inventory usage/transfers remain planned | Stock and vendor/expense balances reconcile to transaction fixtures. |
| 5 | Packages, memberships, advanced promotion rules, wallets, rewards, referrals and reminders | Benefit/expiry/redemption rules tested together; approved test notifications only. |
| 6 | Attendance, salary recording and commissions | Agreed attendance/commission calculations, correction history and reconciliation. |
| 7 | Reporting, feedback and external integrations | Report/export parity, branch filtering, transactional reconciliation and provider delivery tracking. |
| 8 | Migration, UAT, recovery, training and rollout | Approved opening balances, production SQL Server verification, restore rehearsal, business sign-off and staged deployment. |

Security, accessibility, audit events and reconciliation are part of each phase. This is a full-scope roadmap; Phases 1-3 deliver the foundation, operations and core service billing. No vendor backend code, data, URLs, images or credentials are imported.

Billing revisions are deferred at the user's request. Expenses was prioritized next. All future modules must follow [data-migration.md](data-migration.md); source report mapping and reconciliation are release requirements.

The Add & Manage administration delivery now includes coupon/membership definitions, service reminder rules/due preview, manual salary history/export, private provider profiles/files/rate overrides and limited schedule-only accounts, assigned branch profiles and versioned reminder/reward/holiday settings. Transactional benefit application, earned commissions/payroll, message delivery and legacy import adapters remain their respective later milestones. See [add-and-manage.md](add-and-manage.md).
