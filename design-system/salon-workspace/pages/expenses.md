# Expenses implementation override

Extends operations.md and retains the warm ivory/navy palette, semantic colors, 44px controls and local system fonts. UI UX Pro Max `expense management operations dashboard` confirmed the operational App Shell + Filterable Data Table + Detail Panel structure. Its finance palette recommendation was not applied over the existing identity. Focusable errors/input preservation follow the `error summary validation` guidance.

- Add & Manage is a keyboard-accessible collapsible navigation group; Expenses is its first item. The branch remains visible in the workspace header.
- Place the add form above a separate register, matching the supplied functional grouping without copying remote artwork or URLs.
- A type is editable text with server-backed suggestions; payment mode/export format/date convention have a few fixed options and may use dropdowns. Follow the user's autocomplete preference for growing collections.
- Clearly distinguish filter dates from the expense date. Label the total as filtered. Export scope explicitly distinguishes filtered records from all branch data and is independent of table pagination.
- Imports progress from file/configuration to preview to explicit selected-row confirmation. Ready, potential duplicate, invalid, conflicting and already-imported rows use text; color alone is insufficient.
- Preserve input on failure. Never render source HTML, source instructions or formula strings as active UI. Warnings explain missing fields and uncertain duplicates without guessing source data.
- Stack form/filter/export controls at phone widths. Tables scroll in named keyboard-focusable regions. Use the shared dialog focus handling for import/edit and reset temporary viewport overrides after verification.
