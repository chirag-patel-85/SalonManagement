# History report page override

Reuse Salon Workspace local fonts/tokens and Lucide icons. Extend the shared Reports navigation with History. Provide Appointment, Billing and Wallet / client advances view buttons with pressed state, labelled date/currency filters, search/page size/export controls and a named keyboard-scrollable table region.

Retain UI UX Pro Max Table Handling and Overflow Hidden guidance already verified for this report family. Use wrapped service/provider/payment/notes cells, caption and semantic sortable headers. Stack filters on small screens, retain focus/error/loading/disabled feedback, and prevent old-tab data from rendering with a new tab's columns during a request.

Show estimate precision to four decimals and label current branch currency clearly. Unbilled appointments say Not billed; current paid/pending come only from exact linked invoices. Separate grouped currency totals and show current source status. Link saved appointment/invoice/receipt/client IDs to local workflows.

Wallet is explicitly Client advance history with a visible explanation of receipt-cohort/current-credit semantics, not a separate wallet ledger. Show face amount, original advance, current availability and application/release history separately. Appointment-specific advances remain Unavailable. No remote assets, physical-delete buttons or messaging actions are introduced.
