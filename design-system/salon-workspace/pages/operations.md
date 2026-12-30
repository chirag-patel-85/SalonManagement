# Operations workspace implementation override

Applies to all Phase 2 screens and takes precedence over generated MASTER.md recommendations.

Design guidance: UI UX Pro Max, repository commit `336a501bafa5d34c3d91f39b45d35636d410252b`. Searches: `salon operations dashboard calm` with density 7 / variance 3; `keyboard focus modal`; `error summary validation`; React `forms controlled async cleanup`.

## Retained direction

- Adopt the generated **App Shell + Filterable Data Table + Detail Panel** structure and minimal, high-contrast visual hierarchy. Toolbar actions serve working salon teams; no marketing hero on operational pages.
- Retain the existing navy, warm ivory, sage and terracotta identity. The generated pink/lavender palette is a recommendation, not a required change to the established application identity.
- All typography uses locally installed system fonts: Arial / Helvetica for UI, Georgia for decorative editorial emphasis. Do not copy the generated remote font import into application CSS. No new image, script or font network dependencies.
- Use the bundled Lucide SVG family with consistent stroke weight. No emoji navigation/status icons.

## Implementation tokens

Source: `frontend/src/design-system.css`. Default body 16px / 1.5 line height, operational rows and controls 14–16px, supporting text at least 12px. Keyboard focus uses a visible 3px ring. Actions and input controls target a 44px height. Spacing follows 8 / 16 / 24 / 32px tiers.

- Ink / primary: `#242D3D` on `#F8F7F2` or white.
- Muted foreground: `#62665F`; never use pale gray for important row data or help.
- Accent: `#76543C`; surface `#F3E7D9`.
- Success: `#365B43` on `#EDF2E9`.
- Warning: `#77510B` on `#FBF1DA`.
- Info: `#3D577D` on `#E9EFF7`.
- Destructive: `#883E32` on `#F8E9E2`.
- Archived: `#64584F` on `#F1EBE6`.

## Interaction / responsive rules

- Keep modal focus inside, support Escape and Cancel, restore focus to the opener, and retain values after failed submission. Focus the form error summary and link field-validation errors to their inputs.
- Only Owner can change catalogue/team records. Both roles can use front-desk modules; server checks remain authoritative.
- Navigation scrolls within the sidebar so account/logout remain reachable. On mobile it has explicit open/close controls; closed content is hidden from keyboard and accessibility navigation.
- Tables and wide calendars may scroll within named, keyboard-focusable regions; the document itself must not overflow horizontally. Mobile views retain list/day alternatives to dense week/month calendars.
- Show loading and disabled state during saves, retain server conflict messages, and offer availability check before saving without pretending it reserves a slot.
- Status text is always present. Motion respects reduced-motion preference and is never needed for correctness.
- Test at 375px phone, 768px tablet and desktop widths. This release is light theme only; no unverified dark theme is advertised.

## Selection controls (user preference)

Use a native dropdown only for a short, stable set of options (typically ten or fewer), such as payment method, status or discount type. Use searchable autocomplete for dynamic or potentially large collections such as clients, services, employees and invoices, even when development fixtures contain only a few records. Search the server with debounce and bounded suggestions rather than loading/truncating a whole directory. Keep the persisted record ID separate from typed text, require an actual selection, retain existing selections in edit/locked documents, and support keyboard navigation, loading, errors and no-match feedback.
