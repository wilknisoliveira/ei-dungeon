# Implementation Plan and Tasks — Home and Settings Header

**ID** `001-app-header` · **Created** 2026-12-03

**Spec** [spec.md](spec.md) · **Standards** `AGENTS.md`, `web/AGENTS.md`, `web/README.md`

## Technical context

Angular 22, Angular Material M3, strict TypeScript targeting ES2022, and SCSS. Browser-rendered authenticated routes. The pages use the shared handset service and signals for drawer state. Localization uses English source and pt-BR and Spanish XLIFF catalogs. Tests use colocated Jasmine specs and Karma with ChromeHeadless.

## Approach

Render the Settings page heading and active section subtitle ahead of its content cards. Reuse the existing active section state and keep the drawer interactions.
Give the Settings return link an explicit navigation intent that Home consumes for all player roles. Coordinate it with responsive drawer initialization so the mobile default does not close the list on arrival.
Use a shared SCSS layout in both pages for the toolbar groups, dimensions, padding, centering and spacing. Let the content fill the remaining vertical space with its existing scroll behavior.
Preserve the existing control components, theme tokens and localization pipeline.

## Standards check

| Source | Application |
|---|---|
| `AGENTS.md` | Frontend-only scope, three locales, existing role boundaries and build inputs |
| `web/AGENTS.md` | Material tokens, existing typography, standalone conventions, strict templates, matching catalogs and colocated coverage |
| `web/README.md` | Existing localized builds, authenticated route policies and verification commands |

## Files touched

| Path | Change |
|---|---|
| `web/src/app/pages/settings/settings.component.html` | Page heading, live section subtitle and return link |
| `web/src/app/pages/settings/settings.component.scss` | Heading spacing and shared toolbar layout |
| `web/src/app/pages/settings/settings.component.spec.ts` | Heading, drawer and return-link coverage |
| `web/src/app/pages/home/home.component.html` | Shared toolbar grouping and accessible navigation controls |
| `web/src/app/pages/home/home.component.scss` | Shared toolbar layout and available content height |
| `web/src/app/pages/home/home.component.ts` | Recognize explicit campaign-list navigation |
| `web/src/app/pages/home/home.component.spec.ts` | Campaign-list return and ordinary entry coverage |
| `web/src/app/styles/_app-header.scss` | Shared SCSS layout partial |
| `web/src/i18n/messages.xlf` | Extract changed headings and labels |
| `web/src/i18n/messages.pt-BR.xlf` | Maintain Brazilian Portuguese translations |
| `web/src/i18n/messages.es.xlf` | Maintain Spanish translations |
| `AGENTS.md`, `web/AGENTS.md`, `web/README.md` | Review guidance and update affected descriptions where needed |

## Tasks

### Phase 1 — Settings page context (P1)

- [X] T001 [US1] Move the title into the main content in `web/src/app/pages/settings/settings.component.html`. Give Account and Security separate translatable subtitle labels, driven by the same state as the drawer selection. Place the heading and subtitle outside conditional account cards. Remove the old dynamic toolbar translation and align the new heading block to the existing content column in `web/src/app/pages/settings/settings.component.scss`.
- [X] T002 [US1] Update `web/src/app/pages/settings/settings.component.spec.ts` to check the initial heading and subtitle, switching Account to Security, and overlay closure when a section is picked on mobile. (Depends on T001.)

### Phase 2 — Return to campaigns (P2)

- [X] T003 [US2] Move the localized return link before the drawer trigger in `web/src/app/pages/settings/settings.component.html`. Have the existing Router link to Home signal the campaign-list intent. Handle the intent during responsive initialization in `web/src/app/pages/home/home.component.ts`. Keep ordinary Home entry defaults and campaign selection behavior. Keep the intent independent of role-specific Sparks handling and avoid replay after the user dismisses the overlay.
- [X] T004 [US2] Extend `web/src/app/pages/settings/settings.component.spec.ts` and `web/src/app/pages/home/home.component.spec.ts` to cover the first-position return link and destination, visible list after returning on mobile and desktop, and the mobile default on ordinary Home entry. (Depends on T003.)

### Phase 3 — Toolbar alignment (P3)

- [X] T005 [US3] Create `web/src/app/styles/_app-header.scss` with shared responsive sizing, horizontal insets, control gaps and vertical centering. Apply it in `web/src/app/pages/home/home.component.scss` and `web/src/app/pages/settings/settings.component.scss` and use matching leading and trailing groups in the paired `home.component.html` and `settings.component.html`. Replace viewport-height toolbar sizing and adjust the respective content sizing so the chat and Settings remain scrollable. Use existing Material theme tokens and preserve role-gated Sparks, utility controls and menu behavior. Ensure a visible focus indicator, localized accessible control names and 44 × 44 CSS px touch targets. (Execute after T001 and T003 to avoid edits to the same files.)

### Phase 4 — Localization and verification

- [X] T006 Run `npx ng extract-i18n` from `web/`. Reconcile `web/src/i18n/messages.xlf`, `web/src/i18n/messages.pt-BR.xlf` and `web/src/i18n/messages.es.xlf` for the new headings and accessibility names. Remove obsolete units only when no remaining template uses them. (Depends on T001, T003 and T005.)
- [X] T007 Review `AGENTS.md`, `web/AGENTS.md` and `web/README.md` for descriptions affected by shared layout or return behavior. Update affected descriptions and verify references against the implementation. (Depends on T005.)
- [ ] T008 Run the quality gates below. Exercise the three acceptance journeys in both themes, all three locales, and mobile and desktop widths, including 320 CSS px and both sides of 768 px. Check enlarged text and the mobile keyboard, navigation and keyboard focus, and Home with and without Sparks. (Depends on T002, T004, T005, T006 and T007.)

## Execution order

Complete the three user stories in priority order, followed by localization and verification. The title, explicit return and shared layout can each be verified on their own. Execute edits to the same templates sequentially.

## Validation

| Check | Run from `web/` | Expected |
|---|---|---|
| Types | `npx tsc --project tsconfig.app.json --noEmit` | Type checks pass |
| Tests | `npm test -- --watch=false --browsers=ChromeHeadless` | Existing and updated component suites pass |
| Localized production build | Set appropriate `SITE_URL` and `API_URL`, then run `npm run build` | Build passes for all three locales |
| SEO output | `node scripts/verify-seo-output.mjs` with the same `SITE_URL` | Existing output checks pass |
| Dependencies | `npm audit --audit-level=high` | Existing audit gate passes |
| Responsive behavior | Exercise the scenarios in [spec.md](spec.md) | Full headings, aligned controls and a visible list on return |

### Execution evidence

- Type checks passed for application and specs. All 323 Jasmine tests passed in ChromeHeadless.
- The production build and SEO verification passed for en, pt-BR and es. The build reported an initial bundle budget warning and used pt locale data for pt-BR.
- Chromium passed 24 fixture-backed Settings-to-campaign scenarios across four widths (320, 767, 768 and 1280 CSS px), both themes and all three locales. The checks included labels, drawer interactions, alignment, touch targets, focus, enlarged text and reduced viewport height while a form control was focused.
- The Sparks expiry countdown is hidden in compact toolbar panes. The balance and Sparks panel remain available, and the panel shows expiry. This preserves spacing at the desktop breakpoint in pt-BR.
- T008 remains open because npm audit reported three high-severity findings in the existing dependency tree (`engine.io`, `ws` and `socket.io-adapter`). The lockfile is unchanged.
