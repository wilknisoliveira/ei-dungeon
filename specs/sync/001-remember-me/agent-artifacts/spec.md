# Remember me and session restoration

**ID** `001-remember-me` · **Created** 2026-12-06 · **Status** Planned
**Source** EI Dungeon session discussion and explicit acceptance of the in-memory access token and refresh cookie design.

## Overview

The Angular app currently persists both tokens under `tokenInfo`. The protected-route guard redirects when the access JWT expires even if the refresh token remains valid. The new flow makes refresh available during route entry and lets the user choose whether the browser retains the refresh session across restarts.

## User scenarios

### US1 · Restore an active session (P1)

A signed-in player can reload or open a protected page in another tab while the browser session remains available. This works with session cookies alone and delivers value independently of persistent sign-in.

1. **Given** a valid access JWT in memory, **when** the player navigates within the Angular app, **then** the app reuses the JWT without a refresh request.
2. **Given** a valid refresh cookie and an absent or expired access JWT, **when** the player reloads a protected page or opens Guild Mail in another tab, **then** the app restores the session before deciding whether to redirect and preserves the destination.
3. **Given** concurrent calls in one app instance that require renewal, **when** they trigger refresh, **then** they share one refresh request and use its result.
4. **Given** a missing, expired or revoked refresh session, **when** the player opens a protected route, **then** the app prompts for sign-in.
5. **Given** a player signs out, **when** a subsequent page load attempts restoration, **then** it requires sign-in.

### US2 · Choose persistence at sign-in (P2)

A player can choose a persistent session for a personal browser. Verify independently by signing in once with each checkbox value, reopening the browser and checking the cookie and resulting sign-in state.

1. **Given** the player leaves the option unchecked, **when** sign-in succeeds, **then** the browser receives a session cookie and the app can renew while that cookie remains available.
2. **Given** the player checks the option, **when** sign-in succeeds and the browser is reopened with the cookie intact before expiry, **then** the app can restore the session.
3. **Given** a persistent session reaches its server-side absolute expiry, **when** the app tries to refresh, **then** it requires sign-in even if the session has previously rotated.

## Requirements

- **FR-001** Show one localized, unchecked-by-default setting on the sign-in page. Apply its value to email/password and Google. Google sign-in from signup uses the session default.
- **FR-002** Keep access JWTs in Angular memory and use existing Bearer authentication for protected endpoints and gameplay streaming. Use neither local storage nor session storage for authentication tokens. Remove legacy `tokenInfo` without using it to restore a session after upgrade.
- **FR-003** The API issues the refresh credential in a host-only `HttpOnly` cookie scoped to authentication routes. Use `Secure` in HTTPS deployments, a same-site policy compatible with the deployed frontend/API, and the existing trusted-origin model. Credentialed requests must protect cookie-backed authentication writes against cross-site requests.
- **FR-004** Restore using the refresh cookie alone. A valid, expired or previously issued access JWT is unnecessary for restoration. Issue a fresh access JWT using the current account identity and role. Keep refresh tokens hashed on the server. Rotate atomically while preserving the original mode and absolute deadline where applicable.
- **FR-005** Centralize renewal across the route guard, HTTP interceptor and gameplay streaming. Share one in-flight request per app instance. Concurrent tabs using the same cookie must converge on the active session. A losing rotation must not overwrite a successful response or clear its replacement cookie.
- **FR-006** Sign-out revokes the refresh session and clears its cookie even if the access JWT has expired. Password recovery retains existing revocation behavior. The client clears its in-memory authentication on sign-out.
- **FR-007** Persist the checked mode across browser restarts through the cookie expiration. Use a browser session cookie for the unchecked mode. Browser session restoration can retain session cookies according to browser settings.

## Success criteria

- **SC-001** Actions and protected-page navigation work after the access token expires when the browser still has a valid refresh session.
- **SC-002** Both sign-in methods honor both checkbox states. An ordinary browser restart retains only the persistent mode when the browser discards its session cookies.
- **SC-003** F5, opening Guild Mail in a separate tab and simultaneous protected calls complete without an unnecessary sign-in prompt while the refresh session is valid. Internal navigation with a valid JWT triggers zero refresh requests.
- **SC-004** After explicit sign-out or server-side session expiry, reopening a protected page requires sign-in.

## Out of scope

- Storing email or password for autofill, a second checkbox, indefinite sign-in, and moving access JWT authentication to cookies.

## Rejected alternatives

| Option | Reason |
|---|---|
| Keep the access JWT in local storage | It survives reopening and can authenticate until expiry in the unchecked mode. It also leaves a readable credential in persistent storage. |
| Store authentication in session storage | It is tab-scoped and fails to support the Guild Mail tab independently. |
| Store the access JWT in a cookie | This changes the protected API authentication model and its CSRF surface. The accepted design keeps Bearer authentication for protected resources. |

## Assumptions

- Initial persistent absolute lifetime is 30 days from sign-in. Retain the existing 30-minute access JWT and 7-day rolling refresh inactivity window from the verified dev configuration. Cap each rotation at the original persistent deadline.
- Move browser sign-in and renewal to the new contract in a coordinated frontend/API release. A one-time sign-in replaces existing browser sessions stored under `tokenInfo`.
- Current production origins remain same-site and development uses the existing local environment. Verify credentialed requests and cookie attributes in both environments.

## Dependencies

Existing Angular authentication service, route guards, HTTP interceptor and streaming service. Existing ASP.NET Core auth controllers, shared session issuance, hashed refresh-token persistence, and Google sign-in proof flow.
