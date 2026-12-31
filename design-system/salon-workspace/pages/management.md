# Administration modules override

Extends MASTER.md and operations.md; retains the local ivory/navy design, system fonts and Lucide SVG icons. The supplied screenshots define fields, grouping and actions rather than remote assets or records.

UI UX Pro Max query `form validation error feedback --domain ux` returned Forms: Preserve Input After Failed Submit, Submit Feedback and Focusable Error Summary. Applied to versioned add/edit forms: retain values, show processing/success/error state, and provide a focusable field-linked validation summary. Authentication secrets stay in component state only.

- Add the seven Owner menus after existing Expenses, Services and Packages; provider logins use a separate schedule-only portal.
- Repeat inline add form then management table. Service Reminder and Service Provider have independently searchable, sortable, paged active/inactive lists.
- Growing employee/service collections use server autocomplete. Fixed status/type/condition/page-size controls use dropdowns.
- Keep salary totals tied to full filters, with explicit export scope. Label manual salary records and unconfigured messaging/benefit integration honestly.
- Provider sensitive data, commission rules and uploads use Owner-only dialogs. Separate account creation from ordinary profile save and state the account's limited access.
- Software settings groups reminder preferences, point conversion and repeatable holidays; each section saves independently using a shared version.
- Tables use keyboard-sort buttons with aria-sort and named horizontal scroll regions. Forms stack on phone widths; controls retain 44px targets, focus styling and reduced-motion behavior.
- Images come only from authenticated local uploads. The existing CSP permits blob images for these local previews, with no remote font or image domains.
