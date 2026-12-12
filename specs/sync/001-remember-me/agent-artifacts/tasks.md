# Implementation plan and tasks

**ID** `001-remember-me` · **Created** 2026-12-06
**Spec** [spec.md](spec.md) · **Standards** `AGENTS.md`, `api/AGENTS.md`, `web/AGENTS.md`

## Technical context

Angular 22 and TypeScript use browser memory for access JWTs and a browser-managed cookie for refresh. ASP.NET Core on .NET 9 uses the existing JWT bearer setup, PostgreSQL/EF Core refresh persistence and Google proof flow. Tests use xUnit and Jasmine/Karma with ChromeHeadless. The production frontend and API run on separate origins within the same site.

## Approach

- Extend the existing shared session issuer with the refresh mode, rotation state and expiration policy.
- Set the refresh cookie from the email/password and Google sign-in controllers. Keep the refresh credential out of browser response JSON.
- Restore or revoke through the cookie without depending on a surviving access JWT.
- Keep Bearer headers for protected API calls, including streaming. Centralize restoration in the Angular auth service.
- Route all sign-in and renewal results through memory. Remove legacy persisted tokens during the coordinated release.
- Expose one preference for both sign-in methods and verify behavior with separate tabs.

## Standards check

| Source | Application |
|---|---|
| `AGENTS.md` | Maintain API layer boundaries and repository access. Update EN, PT-BR and ES labels. Use placeholders for credentials. |
| `api/AGENTS.md` | Keep controllers thin, preserve rate limiting, document endpoint contracts and give atomic rotation a clearly defined transaction owner. |
| `web/AGENTS.md` | Preserve route and role policy, bearer handling, JWT role decoding, Google proof handling and refresh deduplication. Preserve Guild Mail destination and the Sparks query flow. |

| Approved deviation | Rationale and resolution |
|---|---|
| `web/AGENTS.md` currently requires preserving authentication under the `tokenInfo` local-storage key. | The user accepted removal of persisted authentication credentials in favor of an in-memory access JWT and a refresh cookie. Update that guidance with the implementation and remove the legacy value on upgrade. |

## Files touched

| Files | Change |
|---|---|
| `api/ei-back/Core/Application/Service/Auth/ApplicationSessionService.cs`, `api/ei-back/Core/Domain/Entity/RefreshToken.cs`, `api/ei-back/Infrastructure/Context/Map/RefreshTokenMap.cs`, `api/ei-back/Infrastructure/Context/Repository/RefreshTokenRepository.cs` | Issue and rotate sessions with mode and deadline preserved. Add a migration for schema changes. |
| `api/ei-back/UserInterface/Api/AuthController.cs`, `api/ei-back/UserInterface/Api/GoogleAuthController.cs`, `api/ei-back/Program.cs` | Cookie lifecycle, trusted-origin validation and endpoint contracts. |
| `web/src/app/service/auth/auth.service.ts`, `web/src/app/guards/auth.guard.ts`, `web/src/app/http-interceptors/auth-interceptor.ts`, `web/src/app/service/play/play.service.ts` | Memory, restoration, deduplication, routing and streaming. |
| `web/src/app/pages/auth/auth.component.html`, `web/src/app/pages/auth/auth.component.ts`, `web/src/app/service/auth/google-auth.service.ts`, `web/src/i18n/messages.xlf`, `web/src/i18n/messages.pt-BR.xlf`, `web/src/i18n/messages.es.xlf` | Shared preference for both methods and localized copy. |
| `AGENTS.md`, `api/AGENTS.md`, `web/AGENTS.md`, `api/README.md`, `web/README.md`, `api/ARCHITECTURE.md`, `api/docs/google-auth-setup.md` | Review guidance and update the sections affected by the new contract. |

## Tasks

### Phase 1 · Restore an active session (US1)

- [X] T001 [US1] Implement server-side session mode and expiration in `api/ei-back/Core/Application/Service/Auth/ApplicationSessionService.cs` and `api/ei-back/Core/Domain/Entity/RefreshToken.cs`. In `api/ei-back/Core/Application/UseCase/User/RefreshTokenUseCase.cs`, use the hashed refresh credential to resolve the verified user, issue current claims and rotate within a single transaction. Update `api/ei-back/Core/Application/Repository/IRefreshTokenRepository.cs`, `api/ei-back/Infrastructure/Context/Repository/RefreshTokenRepository.cs` and `api/ei-back/Infrastructure/Context/Map/RefreshTokenMap.cs` for atomic rotation and add the EF migration as needed. Preserve recovery revocation.
- [X] T002 [US1] In `api/ei-back/UserInterface/Api/AuthController.cs` and `api/ei-back/UserInterface/Api/GoogleAuthController.cs`, send a session cookie on sign-in by default. Accept the refresh cookie alone on refresh and logout, return browser access-token data without refresh credentials and clear the cookie on explicit logout. Verify cookie attributes, authentication CORS and trusted-origin handling in `api/ei-back/Program.cs`. Update Swagger summaries and the request/response contracts at the affected endpoints. Preserve Google challenge cookies and rate limits. (depends on T001)
- [X] T003 [US1] In `web/src/app/service/auth/auth.service.ts` and `web/src/app/types/auth/token-object.ts`, implement memory-only access tokens, credentialed session restoration and logout, shared in-flight renewal and removal of legacy `tokenInfo`. In `web/src/app/guards/auth.guard.ts`, wait for restoration before redirecting and preserve the protected destination and existing Guild Mail and Sparks behavior. Reuse the same renewal in `web/src/app/http-interceptors/auth-interceptor.ts` and `web/src/app/service/play/play.service.ts`. Avoid refresh loops and ensure concurrent tabs recover from rotation contention without clearing a valid session. (depends on T002)
- [X] T004 [US1] Add coverage in `api/ei-back.Tests/Infrastructure/ApplicationSessionTests.cs` and `api/ei-back.Tests/Core/Application/UseCase/User/RefreshTokenUseCaseTests.cs` for valid, expired, revoked and concurrent renewal. Cover memory-only state, guard restoration, concurrent 401s and stream retry in `web/src/app/service/auth/auth.service.spec.ts`, `web/src/app/guards/auth.guard.spec.ts`, `web/src/app/http-interceptors/auth-interceptor.spec.ts` and `web/src/app/service/play/play.service.spec.ts`. (depends on T003)

### Phase 2 · Choose persistence at sign-in (US2)

- [X] T005 [US2] Pass the explicit persistence choice through `api/ei-back/Core/Application/UseCase/User/Dtos/LoginDtoRequest.cs`, `api/ei-back/Core/Application/UseCase/User/SigninUseCase.cs`, `api/ei-back/Core/Application/UseCase/GoogleAuth/Dtos/GoogleAuthRequestDto.cs` and `api/ei-back/Core/Application/UseCase/GoogleAuth/GoogleSigninUseCase.cs`. Use the shared issuer in `api/ei-back/Core/Application/Service/Auth/ApplicationSessionService.cs` for both modes. Check expiration of the cookie at sign-in and on rotation in both controllers and expiry at the original deadline in `api/ei-back.Tests/Infrastructure/ApplicationSessionTests.cs`. (depends on T002)
- [X] T006 [US2] Add the unchecked control in `web/src/app/pages/auth/auth.component.html` and `web/src/app/pages/auth/auth.component.ts`. Extend `web/src/app/types/auth/user-login.ts`, `web/src/app/types/auth/google-auth.ts` and `web/src/app/service/auth/google-auth.service.ts` so it applies to password and Google sign-in. Preserve the default for the signup page. Update all three catalogs in `web/src/i18n/` named above and cover submission of both checkbox states in `web/src/app/pages/auth/auth.component.spec.ts` and `web/src/app/service/auth/google-auth.service.spec.ts`. (depends on T003 and T005)

### Phase 3 · Documentation and integration

- [X] T007 Review the standards and docs listed under Files touched. Replace obsolete storage guidance in `web/AGENTS.md`. Update session behavior, API contract, Google sign-in and deployment compatibility in the relevant sections of `api/ARCHITECTURE.md`, `api/README.md`, `web/README.md` and `api/docs/google-auth-setup.md`. Check the root and API guidelines for affected statements. Verify links and cookie examples against the implementation. (depends on T006)
- [ ] T008 Run module quality gates and verify the browser journeys below. Check coordinated frontend/API rollout and confirm that legacy `tokenInfo` is cleared without recreating it. (depends on T004, T006 and T007)

## Execution evidence

On 2026-12-06, the Release build and 231 API tests passed against isolated PostgreSQL. TypeScript, 323 Angular tests, the localized production build and SEO passed. Integrated Chromium covered password sign-in in both modes, legacy storage cleanup, internal navigation, restoration after the access JWT expired, reload, simultaneous Guild Mail tabs and sign-out. The HTTP smoke covered trusted origins, cookie attributes and concurrent rotation. API tests used a substitute Google verifier.

T008 stays open because `npm audit` reported 3 high and 6 moderate findings against the unchanged lockfile. The API build also reported the existing SignalR.Common advisory. Live Google sign-in and production rollout were outside the local check.

## Validation

| Check | Command or action | Expected |
|---|---|---|
| .NET build and tests | `dotnet build api/ei-back.Tests/ei-back.Tests.csproj -c Release` then `dotnet test api/ei-back.Tests/ei-back.Tests.csproj -c Release` | Pass, including persistence tests on an isolated migrated PostgreSQL database where required. |
| Angular quality gates | From `web/`, `npx tsc --project tsconfig.app.json --noEmit`, `npm test -- --watch=false --browsers=ChromeHeadless`, `npm run build`, `node scripts/verify-seo-output.mjs`, and `npm audit --audit-level=high` | Pass with the configured `SITE_URL` and applicable API origin. |
| Browser journeys | Exercise password and Google with each checkbox state. Navigate, refresh, open Guild Mail via the separate tab, reopen the browser, expire and revoke sessions, and sign out. | The outcomes in the spec hold. An ordinary restart check uses a browser profile that discards session cookies. Inspect cookie attributes and verify no authentication tokens remain in browser storage. |
