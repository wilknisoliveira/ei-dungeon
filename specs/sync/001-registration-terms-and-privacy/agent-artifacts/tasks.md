# Implementation Plan and Tasks — Registration Terms and Privacy Policy

**ID** `001-registration-terms-and-privacy` · **Created** 2026-12-05
**Spec** `./spec.md` · **Standards** `AGENTS.md`, `api/AGENTS.md`, `web/AGENTS.md`, `api/ARCHITECTURE.md`

## Technical context

Angular 22, Angular Material, Angular i18n, and localized nginx output on the web. ASP.NET Core 9, EF Core migrations, PostgreSQL, and Google Identity Services on the API integration. Validate with Jasmine/Karma and xUnit. The public documents live in the existing web deployment. The API owns registration and the authoritative Terms version. Older account rows have nullable acceptance fields.

## Approach

1. Publish the localized documents through public, lazy-loaded Angular routes.
2. Add links where visitors, new users, and signed-in players already navigate.
3. Add two nullable fields to `User` and generate the EF migration.
4. Reuse email creation and Google sign-in. Require the version immediately before either path creates a user.
5. Send the exact displayed version only from signup after explicit acceptance. Route an eligible new Google user from login to signup.
6. Verify production privacy facts before publication and coordinate the Terms version across the web and API release.

## Standards check

| Standard | Application |
|---|---|
| `AGENTS.md` and `web/AGENTS.md` | Use standalone lazy-loaded pages, preserve landing-only prerender, localize new text in all three locales, and cover new TypeScript with colocated Jasmine specs. |
| `web/AGENTS.md` | Keep Google Identity Services and its official button, auth API calls in services, and the existing public/localized route conventions. |
| `api/AGENTS.md` and `api/ARCHITECTURE.md` | Validate in application use cases. Preserve email and Google transaction ownership, verification, challenge and link semantics, and document HTTP outcomes in Swagger. |

## Files touched

| File | Change |
|---|---|
| `web/src/app/pages/legal/terms.component.ts`, `web/src/app/pages/legal/terms.component.html`, `web/src/app/pages/legal/terms.component.spec.ts` | Terms page and tests |
| `web/src/app/pages/legal/privacy.component.ts`, `web/src/app/pages/legal/privacy.component.html`, `web/src/app/pages/legal/privacy.component.spec.ts` | Privacy Policy page and tests |
| `web/src/app/pages/routing.modules.ts`, `web/src/app/pages/routing.modules.spec.ts` | Public routes and coverage |
| `web/src/app/pages/landing/components/landing-footer/landing-footer.component.html`, `web/src/app/pages/landing/components/landing-footer/landing-footer.component.ts`, `web/src/app/pages/settings/settings.component.html` | Document links and deletion wording |
| `web/src/app/pages/signup/signup.component.html`, `web/src/app/pages/signup/signup.component.ts`, `web/src/app/pages/signup/signup.component.spec.ts` | Checkbox, links and signup gating |
| `web/src/app/pages/auth/auth.component.ts`, `web/src/app/pages/auth/auth.component.html`, `web/src/app/pages/auth/auth.component.spec.ts` | New-user Google handoff |
| `web/src/app/types/auth/user-signup.ts`, `web/src/app/service/auth/auth.service.ts`, `web/src/app/service/auth/google-auth.service.ts`, `web/src/app/service/auth/google-auth.service.spec.ts` | Version submission and response handling |
| `web/src/i18n/messages.xlf`, `web/src/i18n/messages.pt-BR.xlf`, `web/src/i18n/messages.es.xlf` | Translations |
| `api/ei-back/Core/Domain/Entity/User.cs`, `api/ei-back/Infrastructure/Context/Map/UserMap.cs`, `api/ei-back/Infrastructure/Migrations/EIContextModelSnapshot.cs` | Acceptance fields and generated companion migration |
| `api/ei-back/Core/Application/UseCase/User/Dtos/UserDtoRequest.cs`, `api/ei-back/Core/Application/UseCase/User/CreateUserUseCase.cs`, `api/ei-back/UserInterface/Api/UserController.cs` | Email signup and Swagger contract |
| `api/ei-back/Core/Application/UseCase/GoogleAuth/Dtos/GoogleAuthRequestDto.cs`, `api/ei-back/Core/Application/UseCase/GoogleAuth/GoogleSigninUseCase.cs`, `api/ei-back/UserInterface/Api/GoogleAuthController.cs` | Google signup enforcement and API outcomes |
| `README.md`, `api/README.md`, `api/ARCHITECTURE.md`, `api/docs/google-auth-setup.md`, `web/README.md` | User-facing feature and operator documentation |

## Tasks

### Phase 1 — US1: Public documents and links

T001 remains a publication checkpoint. Development and integration checks for T002 and T003 may use clearly labeled provisional copy while T001 is open.

- [ ] T001 [US1] Prepare content for `web/src/app/pages/legal/terms.component.html` and `web/src/app/pages/legal/privacy.component.html` for product approval. Check AI inputs against `api/ei-back/Core/Application/UseCase/Play/NewUserPlayUseCase.cs` and `api/ei-back/Infrastructure/GenAI/GenAi.cs`. Check live deletion against `api/ei-back/Infrastructure/Context/Map/GameMap.cs`, `api/ei-back/Infrastructure/Context/Map/PlayMap.cs`, and `api/ei-back/Infrastructure/Context/Map/SupportTicketMap.cs`. Confirm actual OpenRouter workspace and key policy, support and email handling, and production backup retention against the operator settings before publishing copy. The backup reference is `../infra/apps/dungeon/DEPLOYMENT.md` in the sibling infrastructure repository. Obtain the responsible party and public contact. Avoid promising that account deletion clears logs, existing backups, or independent providers.
- [X] T002 [US1] Add the Terms and Privacy components and tests named in Files touched. Register and test `/terms` and `/privacy` in `web/src/app/pages/routing.modules.ts` and `web/src/app/pages/routing.modules.spec.ts`. Preserve lazy loading and `web/src/app/app.routes.server.ts` landing-only prerender behavior. Verify direct localized URLs against the production web build. Populate all three catalogs listed in Files touched. (final publication depends on T001)
- [X] T003 [US1] Link both pages in `web/src/app/pages/signup/signup.component.html`, the landing footer component, and `web/src/app/pages/settings/settings.component.html`. Refine the Settings deletion copy to match the confirmed behavior. Verify links use the active locale. (depends on T002; final wording depends on T001)

### Phase 2 — US2: Enforce and persist signup acceptance

- [X] T004 [US2] Add nullable `AcceptedTermsVersion` and `TermsAcceptedAtUtc` to `api/ei-back/Core/Domain/Entity/User.cs` and map them in `api/ei-back/Infrastructure/Context/Map/UserMap.cs`. Generate the EF migration and update `api/ei-back/Infrastructure/Migrations/EIContextModelSnapshot.cs`; verify existing users retain null fields.
- [X] T005 [US2] In `api/ei-back/Core/Application/UseCase/User/Dtos/UserDtoRequest.cs` and `api/ei-back/Core/Application/UseCase/User/CreateUserUseCase.cs`, accept the submitted version, validate the current version in the server before creating the account, and set both fields using server UTC in the existing creation transaction. Preserve verification delivery and document rejected requests in `api/ei-back/UserInterface/Api/UserController.cs`. Cover the invalid/no acceptance and successful persistence cases in `api/ei-back.Tests/Core/Application/UseCase/User/EmailVerificationJourneyTests.cs` or the matching existing registration harness. (depends on T004)
- [X] T006 [US2] In `api/ei-back/Core/Application/UseCase/GoogleAuth/Dtos/GoogleAuthRequestDto.cs` and `api/ei-back/Core/Application/UseCase/GoogleAuth/GoogleSigninUseCase.cs`, accept the version optionally on Google sign-in. Validate and persist it only in the branch that creates an eligible new user. Reuse the same authoritative current version as T005. Return a distinct actionable result for eligible signup that still needs acceptance; preserve existing errors for account linking and non-authoritative email. Keep challenge and link checks and atomic creation. Update Swagger in `api/ei-back/UserInterface/Api/GoogleAuthController.cs`. Cover the new and existing-account cases in `api/ei-back.Tests/Core/Application/UseCase/GoogleAuth/GoogleSigninUseCaseTests.cs` and `api/ei-back.Tests/Infrastructure/GoogleAuthApiTests.cs`. (depends on T004 and T005)
- [X] T007 [US2] Implement the checkbox and version submission in `web/src/app/pages/signup/signup.component.ts`, `web/src/app/pages/signup/signup.component.html`, `web/src/app/types/auth/user-signup.ts`, and both auth services listed in Files touched. Use the existing official button and disabled input, and guard its credential handler when unchecked. Handle a stale version with localized feedback and require the user to review the current Terms. Update the signup and Google service specs and the three translation catalogs. (depends on T002, T003, T005 and T006)
- [X] T008 [US2] In `web/src/app/pages/auth/auth.component.ts` and `web/src/app/pages/auth/auth.component.html`, send eligible new Google users through the existing localized `/signup` path before account creation. Preserve existing login return context and handle the existing linking and email fallback responses. Carry no credential via navigation. Verify the handoff in `web/src/app/pages/auth/auth.component.spec.ts`. (depends on T006 and T007)

### Phase 3 — Documentation and validation

- [X] T009 Review and update affected sections of `README.md`, `api/README.md`, `api/ARCHITECTURE.md`, `api/docs/google-auth-setup.md`, and `web/README.md`. Review `AGENTS.md`, `api/AGENTS.md` and `web/AGENTS.md` for guidance made stale by the implementation and update if required. Document direct document URLs and the Google Auth Platform Branding values for an administrator, and document how the web and API agree on the active version. Verify document links and examples. (depends on T003 and T008)
- [ ] T010 Run `dotnet build api/ei-back.Tests/ei-back.Tests.csproj -c Release` and `dotnet test api/ei-back.Tests/ei-back.Tests.csproj -c Release`; use an isolated migrated PostgreSQL database for persistence cases. From `web/`, run `npx tsc --project tsconfig.app.json --noEmit`, `npm test -- --watch=false --browsers=ChromeHeadless`, `npm run build` with the configured `SITE_URL`, `node scripts/verify-seo-output.mjs` using the same `SITE_URL`, and `npm audit --audit-level=high`. Browser-check direct localized document URLs and both registration routes, including a wrong version, existing Google login, and the logged-in Settings links. (depends on T009)

## Validation results

- Release API build and all 227 backend tests passed with a disposable PostgreSQL 16 database. The migration was applied and legacy user rows retain null acceptance fields.
- TypeScript, all 325 Chrome Headless tests, the localized production web build, and the SEO verification passed. The Nginx configuration served the compiled Terms and Privacy routes directly in all three locales, and the Portuguese signup rendered the checkbox and both links.
- The full npm audit reports three high and six moderate findings in the existing dependency lockfile. The production-only audit reports zero vulnerabilities.
- A live Google account journey remains to be checked with the release OAuth client after the approved documents are ready. The application tests cover both the signup handoff and the returning-account path.
