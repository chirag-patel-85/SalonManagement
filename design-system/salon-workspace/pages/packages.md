# Packages implementation override

Extends the existing master and operations.md. UI UX Pro Max searches for `package builder management dashboard` and the narrower `admin dashboard data table` did not produce a verified package-builder match. The following is an explicit application-specific fallback using the established salon design system, rather than the unrelated storytelling/IoT recommendations.

- Packages follows Services under Add & Manage. Match the supplied functional grouping: inline definition form, repeatable service rows, calculated worth/savings and management table.
- Use category and service autocomplete with server search. Category is an optional filter and fills from the selected service. Keep the short status/validity/page-size choices as dropdowns.
- Explicitly label unit price versus quantity and line total. Give each service row numbered accessible labels and a remove action. Preserve at least one row.
- Show negative savings honestly; avoid division by zero. Backend decimal arithmetic remains authoritative.
- Use existing warm ivory/navy colors, local system fonts, Lucide SVG icons, 44px controls and focus/reduced-motion rules. No external fonts, reference-site images or URLs.
- Stack form controls at phone widths. Tables scroll inside named focusable regions. Keep action names distinct for assistive technology.
- Editing opens a focus-managed dialog; retain input on errors and block dismissal during save. Delete explains recovery; deleted packages have a Restore action.
