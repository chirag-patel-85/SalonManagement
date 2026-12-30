# Billing workspace override

Extends operations.md and the existing local design tokens. UI UX Pro Max search `salon billing operations dashboard` (density 7 / variance 3) confirmed the App Shell + Filterable Data Table + Detail Panel pattern. The focused `error summary validation` search confirmed input preservation and a focusable error summary. No generated font imports or remote assets are used.

- Four all-time totals distinguish issued revenue, received funds, invoice dues and unused credit. Never combine advance credit with outstanding dues silently.
- Invoices, payments, advances and dues have explicit text tabs, search and paging. Draft, partial, paid, void and reversed states include text as well as semantic colors.
- Creation saves a draft for authoritative total review. Issuing is a separate action. Financial corrections require a visible explanation and a reason; the server restricts them to Owner.
- Payment forms state that recording does not initiate an external charge. A split payment is represented by separate receipts. Allocation dialogs show the available credit and invoice balance.
- Use 44px controls, visible focus, dialog focus containment, disabled saving actions, errors that preserve entered values and no page-level horizontal overflow.
- Print uses local CSS and the current persisted document. Browser print may save PDF; do not load third-party PDF/fonts/scripts.
- Retain the operations warm ivory/navy/sage palette and system fonts. Check desktop, 768px tablet and 375px phone layouts.

- User preference: clients, service lines and outstanding-invoice selection use server-searched autocomplete. Small fixed sets (payment method, discount type and status) keep native dropdowns. This rule applies to future selection UI too; see operations.md.
- Autocomplete keeps keyboard focus on its combobox, announces results/loading, supports arrows/Enter/Escape, aborts stale requests and rejects unselected typed text. Existing/locked selections show their saved record without requiring another selection.
