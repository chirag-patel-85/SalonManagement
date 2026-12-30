# Architecture and API contract

## Boundaries

React JavaScript SPA → same-origin `/api` → ASP.NET Core 11 → EF Core / Identity → database.

The backend is a modular monolith: **Domain** owns business entities, **Application** owns contracts/rules, **Infrastructure** owns persistence/Identity, and **Api** composes HTTP/authentication. Future modules remain in the same deployable backend with explicit boundaries. Keep calculations and authorization on the server.

The Vite development server proxies `/api` to the local backend. Built frontend files can be served by the backend from `wwwroot`, avoiding cross-origin cookies and a production CORS dependency. The repository references no remote branding, fonts, artwork, images, scripts, or application URLs. The favicon and decorative artwork are original local SVG/CSS.

## API

| Method / route | Authentication | Result |
|---|---|---|
| GET /api/health | Public | Process health; does not assert database availability. |
| GET /api/auth/csrf | Public | CSRF request token; paired HttpOnly antiforgery cookie. Refresh after login/logout. |
| POST /api/auth/login | CSRF; rate limited | Email/password → session cookie; no selected branch. 400 invalid input/CSRF; 401 invalid/locked account; 429 throttle. |
| GET /api/auth/me | Session | User ID, display name/email/roles, allowed selected branch or null, expiry. |
| GET /api/branches | Session | Assigned active branches only. |
| POST /api/session/branch | Session + CSRF | `{ "branchId": "guid" }` → selected branch; 403 inaccessible/inactive/unknown ID. |
| GET /api/workspace | Session + allowed selection | Branch context and honest foundation status. 409 no selection, 403 lost access. |
| POST /api/auth/logout | Session + CSRF | Deletes server session and expires cookie; 204. |
| GET /openapi/v1.json | Development only | Generated OpenAPI contract. |

Errors use HTTP statuses and Problem Details; operational field-validation failures include a field-error map. Auth failures return statuses rather than HTML redirects. API responses are `no-store`. Phase 2 operational CRUD/calendar contracts are documented in [phase-2.md](phase-2.md). Phase 3 invoices, receipts, advances and dues use the same session/branch/CSRF boundary; their contracts and transactional rules are in [phase-3.md](phase-3.md). Registration, password reset and login-user administration remain later scope.

## Security and deployment assumptions

- Identity handles password hashing, validation, lockout and security stamps; cookies contain protected authentication tickets.
- Every mutating API request requires antiforgery validation, including login. SameSite Strict and same-origin deployment are intentional. Logout is POST.
- Request throttling is per remote IP; account lockout is per user. Configure trusted reverse proxies and centralized rate limiting before multi-instance deployment; do not trust arbitrary forwarded headers.
- Use HTTPS, secure cookie policy and persisted/protected Data Protection keys in deployment. Configure host names and connection strings outside source control. Multi-instance deployments share appropriate Data Protection keys and a database.
- Development fixtures run only in Development; production provisioning of the initial owner/account/branch is a separate controlled step. There is no public registration endpoint.
- The production CSP restricts resources to self. Vite uses its own development headers; production build must be used to verify deployment CSP.
- Logs/audit events omit passwords/tokens. Retention, recovery, user administration, MFA, production secret management and deployment monitoring need explicit rollout work.

## Frontend behavior

Authentication state is loaded from the server; branch selection is session-backed. The hash navigation is deliberately small and local to this foundation. Planned modules render an explicit release-status page, not fake data. HTTP 401 resets the UI to sign-in. Network/validation errors keep the form available. Forms use native labels, appropriate autocomplete, keyboard focus styles, loading/disabled states and accessible alerts. Navigation collapses on narrow screens.

## Technical decisions

| Decision | Reason / consequence |
|---|---|
| .NET 11 and React 19.3 | Latest stable versions verified at implementation; exact packages and SDK pinned. |
| Plain JavaScript React | Matches requested frontend language; no TypeScript build layer. |
| SQL Server deployment / SQLite development | Agreed target retained while fresh checkout runs without an external database. Provider-specific migration behavior documented. |
| Cookie sessions rather than browser-stored bearer tokens | Same-origin browser application; server logout revokes the workspace session. |
| Per-session branch selection | Different browsers can work in different branches without changing each other's context. |
| No business metrics in Phase 1 | Dashboard communicates actual account/branch status; later calculations require transactional data. |

Public framework references: [React releases](https://react.dev/versions), [.NET downloads](https://dotnet.microsoft.com/en-us/download/dotnet), [ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity). These are documentation links, never runtime dependencies.
