# Services implementation override

Extends operations.md. UI UX Pro Max `service catalogue management dashboard` confirmed the operational App Shell + Filterable Data Table + Detail Panel pattern. Retain the established warm ivory/navy palette, local system fonts and Lucide SVG icons rather than its unrelated scholarly-font/color suggestions.

- Services follows Expenses under Add & Manage. Keep an inline add form above management, matching the supplied functional grouping without copying site URLs, assets or browser chrome.
- Category selection is autocomplete backed by server search, even when development fixtures have few categories. Small fixed audience/status/format lists remain dropdowns.
- The View category modal includes add/rename/search/sort/paging and recoverable delete/restore. Do not stack confirmation dialogs inside that modal; use an inline confirmation.
- Use text labels for hidden/deleted and zero-duration states. Zero is valid catalogue data but requires a scheduling warning; do not silently change a source value.
- Sort controls use keyboard-accessible buttons and aria-sort; dense tables scroll inside a named focusable region. Form/filter controls stack on phone widths.
- Import progresses from file to review to explicit selected-row confirmation. Show category-creation count, missing-source-field warnings and duplicate/conflict states before save.
- Deletion explains recoverability and preserved transaction snapshots. Mutations retain values/errors and disable saving actions while processing.
- Respect the shared 44px controls, focus styling and reduced-motion rules. All resources remain local.
