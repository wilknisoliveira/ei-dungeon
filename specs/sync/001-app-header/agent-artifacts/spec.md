# Feature Specification — Home and Settings Header

**ID** `001-app-header` · **Created** 2026-12-03 · **Status** Draft

**Source** Design decisions in the current Aipartner discussion.

## Overview

Home and Settings use separate header layouts. Settings fits its drawer trigger, return action, and title beside the language and theme controls. The pt-BR catalog renders the dynamic toolbar title as “Configurações”, which crowds narrow screens. Move page context into the content, keep the drawer, and apply a consistent toolbar layout across both pages.

## User scenarios

### User Story 1 — Identify the open Settings section (P1)

A player can identify their location in Settings after closing the drawer. This directly addresses the cramped translated title while keeping the existing section navigation.

**Independent test** Open Settings in pt-BR on a narrow viewport and use the drawer to switch sections.

1. **Given** Settings opens to Account, **When** the page renders, **Then** the content shows “Configurações” followed by “Conta”, and the toolbar contains only controls.
2. **Given** the Settings drawer is open on mobile, **When** the player selects Security, **Then** the drawer closes and “Segurança” becomes the visible subtitle under “Configurações”.

### User Story 2 — Return to the campaign list (P2)

A player can leave Settings and see their campaigns in one action. This works independently of the title layout.

**Independent test** Open Settings directly on mobile and activate the toolbar return link.

1. **Given** Settings was opened directly or from Home, **When** the player activates the first toolbar control, **Then** Home opens with the campaign list already visible.
2. **Given** the list is visible after returning on mobile, **When** the player chooses a campaign, **Then** Home opens the selected campaign and closes the overlay as it does today.

### User Story 3 — Use consistently aligned controls (P3)

A player can find the header controls in the same visual structure when switching pages. Verify the shared layout on each page independently of title and return handling.

1. **Given** both pages are viewed at the same viewport and drawer mode, **When** their headers are compared, **Then** header height, side padding, spacing rules and vertical centering match.
2. **Given** Home displays Sparks for an eligible player, **When** viewed on mobile, **Then** the compact balance, language, theme and profile controls remain usable in their existing order.

## Requirements

- **FR-001** Settings shows a localized page heading and a localized Account or Security subtitle in the content. Section selection updates the subtitle independently of account data availability.
- **FR-002** Settings keeps its section drawer and its existing desktop side mode and mobile overlay behavior.
- **FR-003** In Settings the left group begins with the return link and then the drawer trigger. The right group contains language and theme. Home keeps its drawer trigger and the Sparks, language, theme and profile controls with their existing visibility rules.
- **FR-004** The return link has a localized accessible name that identifies the campaign list. It navigates to localized Home with the campaign list visible on desktop and mobile, regardless of browser history.
- **FR-005** Home and Settings share responsive toolbar layout rules. Toolbar controls have visible keyboard focus and touch targets of at least 44 × 44 CSS pixels.
- **FR-006** The header and page context are usable in English, pt-BR and Spanish with the existing light and dark themes.

## Success criteria

- **SC-001** At a narrow mobile viewport, “Configurações”, “Conta” and “Segurança” fit in the content as applicable, with no clipping or horizontal scroll caused by the header or headings.
- **SC-002** One activation from Settings reveals the campaign list on Home, including on widths below 768 px.
- **SC-003** At each tested breakpoint, both bars have matching height and insets relative to their content panes, with vertically centered controls.

## Out of scope

- Mobile tabs replacing the Settings drawer.
- Changes to other headers, account forms, campaign selection behavior after a user picks an item, or the API.

## Rejected alternatives

| Option | Reason |
|---|---|
| Keep the Settings title in the toolbar | The translated title competes with navigation and utility controls on small screens. |
| Replace the Settings drawer with mobile tabs | The user chose to keep the drawer for now. |
| Resume the last open campaign from the return link | The user chose the campaign list as the destination. |

## Assumptions

- Opening the mobile campaign drawer is specific to the explicit return from Settings. Ordinary Home navigation retains its current drawer default.
- Use the existing icon-based control style for the return link. A visible desktop text label was discussed as optional.
- Use a 320 CSS px viewport as a narrow-width validation case. Existing breakpoints govern the drawer modes.

## Dependencies

Existing Angular Material drawers and controls, Angular Router, the shared handset service, and Angular localization catalogs.
