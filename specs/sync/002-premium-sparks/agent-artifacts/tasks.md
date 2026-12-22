# Premium Sparks implementation tasks

002-premium-sparks · Launch policies defined 2026-12-20 · [Specification](./spec.md)

## Technical context

ASP.NET Core .NET 9, EF Core, PostgreSQL, OpenRouter, administrative mail, Angular 22 and Material. xUnit, FakeItEasy, FluentAssertions and Jasmine/Karma. Stripe-hosted subscription Checkout and IPinfo Lite API.

## Approach

Use FR-033–048 as the delegated launch rules. Preserve Free data and Admin exemptions. No Premium account backfill is needed.
Use one Premium plan with fixed monthly prices of BRL 39.90 in Brazil and USD 7.99 elsewhere. Each paid period grants 750 Sparks.
Extend grant accounting and preserve existing reservation and replay behavior.
Share Free refill allocation across player roles.
Apply the coverage restriction to Free distribution and keep Premium independent of Free cycle state.
Reuse existing observation, notification and Admin paths.
Use the official WildForges sandbox planner result (hosted_web_0001) for standard hosted subscriptions and Customer Portal. Complete external validations before commercial launch.

## Standards check

| Source | Required practice |
|---|---|
| AGENTS.md | Internal GUID ownership, shared email conventions, three player locales and English-only Admin |
| api/AGENTS.md, api/README.md, api/ARCHITECTURE.md | Single-operation use cases, repositories, existing transaction boundaries and backend tests |
| web/AGENTS.md, web/README.md | Guarded lazy Admin, services for HTTP, colocated tests for every new TypeScript file |

## Files touched

Provisional paths by task. New Premium components and integration paths are suggestions.

| Task | Files |
|---|---|
| T014 | `AGENTS.md` (edit), `.agents/skills/pricing/SKILL.md` (verify) |
| T028 | `AGENTS.md`, `web/AGENTS.md`, `.codex/agents/frontend.toml`, `.agents/skills/cro/SKILL.md` (verify) |
| T001 | `specs/local/002-premium-sparks/agent-artifacts/spec.md` |
| T015 | `api/ei-back/Infrastructure/Services/IpInfoLiteClient.cs`, `api/ei-back/Core/Application/Service/Subscription/PremiumOfferService.cs`, `api/README.md` |
| T016 | `web/src/app/service/subscription/premium-offer.service.ts`, `web/src/app/service/subscription/premium-offer.service.spec.ts`, `web/src/app/pages/home/home.component.ts` |
| T017 | `api/ei-back/Infrastructure/Services/StripeCheckoutService.cs`, `api/ei-back/UserInterface/Api/SubscriptionController.cs`, `api/ei-back.Tests/Infrastructure/PremiumCheckoutTests.cs` |
| T018 | `api/ei-back/Infrastructure/Services/StripePortalService.cs`, `api/ei-back/UserInterface/Api/SubscriptionController.cs`, `web/src/app/pages/settings/settings.component.ts`, `web/src/app/pages/settings/settings.component.spec.ts` |
| T019 | `api/ei-back/Core/Application/Service/Subscription/SubscriptionLifecycleService.cs`, `api/ei-back/Core/Application/Service/Sparks/SparkAllocationService.cs`, `api/ei-back.Tests/Infrastructure/SubscriptionLifecycleTests.cs` |
| T020 | `api/README.md`, `api/ARCHITECTURE.md`, `specs/local/002-premium-sparks/agent-artifacts/spec.md` (cost reference) |
| T021 | `api/ei-back/Core/Domain/Enums/SupportTicketType.cs`, `api/ei-back/Core/Application/UseCase/SupportTicket/CreateSupportTicketUseCase.cs` |
| T022 | `web/src/app/pages/support-tickets/support-tickets.component.ts`, `web/src/app/pages/support-tickets/support-tickets.component.spec.ts`, `web/src/app/pages/admin/support-tickets/admin-support-tickets.component.ts`, `web/src/app/pages/admin/support-tickets/admin-support-tickets.component.spec.ts` |
| T002 | `api/ei-back/Core/Domain/Entity/SparkGrant.cs`, `api/ei-back/Core/Domain/Enums/SparkGrantKind.cs`, `api/ei-back/Infrastructure/Context/Map/SparkMap.cs` |
| T003 | `api/ei-back/Core/Application/Service/Sparks/SparkAllocationService.cs`, `api/ei-back/Core/Application/Service/Sparks/SparkReservationService.cs` |
| T004 | `api/ei-back/UserInterface/Api/SparksController.cs`, `api/ei-back/UserInterface/Api/GameController.cs`, `api/ei-back/UserInterface/Api/PlayController.cs` |
| T005 | `api/ei-back/Infrastructure/Context/Repository/SparkRepository.cs` |
| T006 | `web/src/app/service/sparks/sparks.service.ts`, `web/src/app/pages/home/components/sparks-panel/sparks-panel.component.ts`, `web/src/i18n/messages.xlf`, `web/src/i18n/messages.pt-BR.xlf`, `web/src/i18n/messages.es.xlf` |
| T007 | `api/ei-back.Tests/Infrastructure/SparkOperationsTests.cs`, `web/src/app/service/sparks/sparks.service.spec.ts` |
| T008 | `api/ei-back/Core/Application/Service/Sparks/SparkOperationalPolicy.cs`, `api/ei-back/Core/Application/Service/Sparks/SparkCycleOperations.cs` |
| T009 | `api/ei-back/Core/Application/Service/Sparks/SparkAllocationService.cs`, `api/ei-back.Tests/Infrastructure/SparkCycleOperationsTests.cs` |
| T010 | `api/ei-back/Core/Application/Service/Sparks/SparkNotifications.cs`, `api/ei-back.Tests/Infrastructure/SparkOperationalPolicyTests.cs` |
| T011 | `api/ei-back/UserInterface/Api/AdminSparksController.cs`, `api/ei-back/Core/Application/UseCase/Sparks/Dtos/SparkDtos.cs`, `web/src/app/service/admin/admin-sparks.service.ts` |
| T012 | `web/src/app/pages/admin/admin.component.ts`, `web/src/app/pages/admin/admin.component.html`, `web/src/app/pages/admin/sparks/admin-sparks.component.ts`, `web/src/app/pages/admin/premium-sparks/premium-sparks.component.ts`, `web/src/app/pages/admin/premium-sparks/premium-sparks.component.spec.ts` |
| T013 | `AGENTS.md`, `api/AGENTS.md`, `api/README.md`, `api/ARCHITECTURE.md`, `web/AGENTS.md`, `web/README.md` |
| T023 | `web/src/app/pages/admin/support-tickets/admin-support-tickets.component.ts`, `web/src/app/pages/admin/support-tickets/admin-support-tickets.component.spec.ts` |
| T024–T025 | `api/ei-back/Core/Application/Service/Subscription/SubscriptionLifecycleService.cs`, `api/ei-back.Tests/Infrastructure/SubscriptionLifecycleTests.cs` |
| T026 | `api/ei-back/Core/Application/Service/Email/SubscriptionNotificationService.cs`, `api/ei-back/Core/Application/Service/Email/Templates/NotificationEmailTemplate.cs` (reuse), `api/ei-back.Tests/Core/Application/Service/Email/SubscriptionNotificationTests.cs` |
| T027 | `api/README.md` |
| T029 | `web/src/app/pages/landing/landing.component.html`, `web/src/app/pages/landing/landing.component.spec.ts`, `web/src/app/pages/landing/components/landing-header/landing-header.component.html`, `web/src/app/pages/landing/components/landing-faq/landing-faq.component.ts` |
| T046 | `web/src/app/pages/landing/landing.component.*`, `web/src/app/service/subscription/premium-offer.service.ts`, `web/src/i18n/messages.xlf`, `web/src/i18n/messages.pt-BR.xlf`, `web/src/i18n/messages.es.xlf` |
| T030 | `web/src/app/pages/routing.modules.ts`, `web/src/app/pages/premium/premium.component.ts`, `web/src/app/pages/premium/premium.component.html`, `web/src/app/pages/premium/premium.component.spec.ts` |
| T031 | `web/src/app/shared/premium-offer/premium-offer.component.ts`, `web/src/app/shared/premium-offer/premium-offer.component.html`, `web/src/app/shared/premium-offer/premium-offer.component.spec.ts` |
| T032 | `web/src/app/pages/home/components/sparks-panel/sparks-panel.component.html`, `web/src/app/pages/home/components/sparks-panel/sparks-panel.component.ts`, `web/src/app/pages/home/components/sparks-panel/sparks-panel.component.spec.ts`, `web/src/app/pages/home/home.component.ts`, `web/src/app/pages/home/components/chat/chat.component.ts`, `web/src/app/pages/home/components/first-steps/first-steps.component.ts` |
| T033 | `web/src/app/pages/auth/auth.component.ts`, `web/src/app/pages/signup/signup.component.ts`, `web/src/app/pages/email-verification/email-verification.component.ts`, `web/src/app/pages/forgot-password/forgot-password.component.ts`, `web/src/app/pages/reset-password/reset-password.component.ts`, `web/src/app/guards/auth.guard.ts`, `web/src/app/service/subscription/purchase-intent.service.ts`, `web/src/app/service/subscription/purchase-intent.service.spec.ts` |
| T034 | `web/src/app/pages/premium-return/premium-return.component.ts`, `web/src/app/pages/premium-return/premium-return.component.html`, `web/src/app/pages/premium-return/premium-return.component.spec.ts`, `web/src/app/pages/routing.modules.ts`, `web/src/app/pages/home/home.component.ts` |
| T035 | `web/src/app/pages/settings/settings.component.html`, `web/src/app/pages/settings/settings.component.ts`, `web/src/app/pages/settings/settings.component.spec.ts`, `web/src/app/pages/support-tickets/support-tickets.component.ts` |
| T036 | `web/src/app/pages/home/home.component.html`, `web/src/app/pages/home/home.component.ts`, `web/src/app/pages/home/home.component.spec.ts`, `web/src/app/pages/settings/settings.component.html` |
| T037 | `web/src/app/pages/admin/admin/admin.component.html`, `web/src/app/pages/admin/sparks/admin-sparks.component.html`, `web/src/app/pages/admin/premium-sparks/premium-sparks.component.html`, `web/src/app/pages/admin/support-tickets/admin-support-tickets/admin-support-tickets.component.html` |

T045 covers `AGENTS.md`, `web/src/app/pages/routing.modules.ts`, `api/ei-back/Infrastructure/Services/StripeCheckoutService.cs` and all UI paths listed above.

Additional task paths are shared with T002–T012, T015–T019 and T023–T025 as indicated below.

## Tasks


### Repository guidance

- [X] T014 [Setup] Add a link to `.agents/skills/pricing/SKILL.md` under Repository Skills in root `AGENTS.md` for subscription packaging, tier selection, allowances and pricing decisions. Verify the link resolves from the repository root and matches the installed skill.
- [X] T028 [Setup] After T014, reference the repository CRO skill for conversion reviews of landing pages, subscription offers and purchase flows. Link `.agents/skills/cro/SKILL.md` from `AGENTS.md` and `../.agents/skills/cro/SKILL.md` from `web/AGENTS.md`. Add the same scope and repository skill path to `.codex/agents/frontend.toml` alongside landing-page-copywriter. Verify both links, parse the TOML and exercise the frontend profile with a read-only review of the Sparks-to-Premium journey. Inspect tool activity and findings to confirm it loads and applies CRO guidance.

### Foundational

- [X] T001 [Foundational] Derive shared player status, grant breakdown, queue, entitlement and coverage contracts from FR-033–048 in `specs/local/002-premium-sparks/agent-artifacts/spec.md`. Include per-lot expiry, reservation state and paid period identity. Preserve existing Free data. Exclude any Premium backfill.
- [X] T002 [Foundational] Model paid periods and grant origin, allow individual expiry and preserve existing Free grants, unique initial grants and receipts through migration. Start at `api/ei-back/Core/Domain/Entity/SparkGrant.cs` and cover all paths listed for this task.

### US1 (P1)

- [X] T015 [US1] In `api/ei-back/Infrastructure/Services/IpInfoLiteClient.cs` and the T015 files, resolve the trusted client IP, cache briefly per IP and map BR to BRL, everything else including lookup failure to USD. Keep credentials backend-only. Document IPinfo attribution with a link. Apply AGENTS.md configuration and production parity rules.
- [X] T016 [US1] Use `web/src/app/service/subscription/premium-offer.service.ts` and T016 files for one server-selected offer shared by public and contextual entry. Test both currencies and preserve player localization per T006.
- [ ] T017 [US1] Follow official Stripe guidance in `AGENTS.md`. In `api/ei-back/Infrastructure/Services/StripeCheckoutService.cs` and T017 files require authenticated GUID ownership and prevent duplicate subscriptions. Create hosted Checkout from the validated offer with immediate payment, no trial and automatic monthly renewal in the contracted currency. Verify signed events before T003 grants. Test retries and browser abandonment in sandbox.

- [X] T003 [US1] Issue 750 Sparks once per paid period in both pricing regions and handle overlapping balances and refill eligibility per approved rules. Start at `api/ei-back/Core/Application/Service/Sparks/SparkAllocationService.cs` and cover all paths listed for this task.
- [X] T004 [US1] Enable Premium status, requests, queue decisions and gameplay debits while preserving Admin exemptions. Start at `api/ei-back/UserInterface/Api/SparksController.cs` and cover all paths listed for this task.
- [X] T005 [US1] Include eligible subscribers with agreed priority and isolate Free capacity accounting. Start at `api/ei-back/Infrastructure/Context/Repository/SparkRepository.cs` and cover all paths listed for this task.
- [X] T006 [US1] Expose balance, expiry and queue interactions for subscribers, preserving drafts and updating player translations. Start at `web/src/app/service/sparks/sparks.service.ts` and cover all paths listed for this task.
- [X] T007 [US1] Test issuance retries, expiry, replay, refill priority and spending with legacy grants. Start at `api/ei-back.Tests/Infrastructure/SparkOperationsTests.cs` and cover all paths listed for this task.

### US4 (P1) — Subscription lifecycle

- [ ] T018 [US4] In `api/ei-back/Infrastructure/Services/StripePortalService.cs` and T018 files open short-lived customer-bound portal sessions from Settings. Show renewal or expiry, allow cancellation at term end and reversal until then. Verify access isolation and pending-payment access. Localize all player copy as in T006.
- [ ] T019 [US4] In `api/ei-back/Core/Application/Service/Subscription/SubscriptionLifecycleService.cs` and T019 files implement FR-017–019. In sandbox test first renewal failure pause, Smart Retries (up to eight additional attempts in 14 days), anchor reset on successful recovery and cancellation on exhaustion. Verify invoice adjustments, no duplicate charge or grant, reordered events, Free eligibility, queue priority and capacity at each transition. Check account-wide settings and flexible billing eligibility before relying on automatic pause.
- [ ] T020 [US4] Before commercial launch document checks in `api/README.md` and T020 guidance. Confirm business address and product tax category for Free Threshold Monitoring. Require tax review including Brazil and international sales. Verify recurring USD eligibility, public versus account fees and both cost examples against actual applicable pricing. Review FR-045–047 against applicable consumer obligations before launch.

### US2 (P1)

- [X] T008 [US2] Calculate coverage from confirmed observations and commitments using the approved forecast and margin. Keep Free reset independent. Start at `api/ei-back/Core/Application/Service/Sparks/SparkOperationalPolicy.cs` and cover all paths listed for this task.
- [X] T009 [US2] Apply the restriction under the existing allocation lock to direct and queued awards, including rollover. Verify recovery preserves independent Free blocks. Start at `api/ei-back/Core/Application/Service/Sparks/SparkAllocationService.cs` and cover all paths listed for this task.
- [X] T010 [US2] Reuse administrative delivery and retry safeguards for warnings and purchase notices. Test thresholds and deficit amounts. Start at `api/ei-back/Core/Application/Service/Sparks/SparkNotifications.cs` and cover all paths listed for this task.

### US3 (P2)

- [X] T011 [US3] Expose separate capacity data and settings through Admin-only operations and align client contracts. Start at `api/ei-back/UserInterface/Api/AdminSparksController.cs` and cover all paths listed for this task.
- [X] T012 [US3] Keep Free controls and add a separate Premium section in lazy Admin navigation. Test English-only rendering and settings changes. Start at `web/src/app/pages/admin/admin.component.ts` and cover all paths listed for this task.


### US5 (P2) — Refund requests

- [X] T021 [US5] Extend `api/ei-back/Core/Domain/Enums/SupportTicketType.cs` with Payments and subscriptions, preserving existing values. Verify the T021 creation flow supports this category with existing ownership, notifications and private replies. Test FR-021 without financial side effects.
- [X] T022 [US5] After T021, expose the category in `web/src/app/pages/support-tickets/support-tickets.component.ts` and the T022 administrative ticket list and filters. Cover individual review and replies in the listed specs. Use T006 catalogs for player strings and English only for Admin.

- [ ] T023 [US5] After T022, support first-purchase and renewal review in `web/src/app/pages/admin/support-tickets/admin-support-tickets.component.ts`. Show payment and request dates and consumption of the specific paid grant. Test day seven, late review, first purchase without justification, zero versus one renewal Spark and free-only usage in the T023 spec. Keep execution in Stripe Dashboard.
- [ ] T024 [US5] After T019, reconcile verified Stripe refund events in `api/ei-back/Core/Application/Service/Subscription/SubscriptionLifecycleService.cs`. Apply FR-024 once per confirmed full refund. Test pending, failed, repeated, older and duplicate-charge refunds, future billing cancellation and SC-009 in the listed lifecycle tests.

### US6 (P2) — Disputes

- [ ] T025 [US6] In `api/ei-back/Core/Application/Service/Subscription/SubscriptionLifecycleService.cs` reconcile verified dispute events with the affected payment. Apply FR-028, notify existing administrative recipients and leave response decisions in Stripe Dashboard. Test SC-010, replay and out-of-order delivery in the listed lifecycle tests.

### US7 (P2) — Communications

- [ ] T026 [US7] Implement FR-027 in `api/ei-back/Core/Application/Service/Email/SubscriptionNotificationService.cs` using the shared template and equivalent plain text in all three languages. Verify SC-011 with a controlled clock, replay, early resolution and delayed delivery in the listed notification tests.
- [ ] T027 [US7] Document and verify the Stripe Dashboard configuration in `api/README.md` for FR-025–026. Check credit card eligibility, `WILDFORGES EI DUNGEON`, payment and refund receipts, disabled renewal and card expiry reminders and suppression of duplicate retry notices. Record any unsupported settings before launch.

### US8 (P1) — Purchase and management screens

Use the nine stages in spec.md as the screen contract. Run T031 before its consumers T030, T032 and T035. Reuse T016–T019 and complete T021–T022 before ticket links. Apply T006 catalogs to all player changes, with colocated tests for new TypeScript files and affected flows. New paths are proposed.

- [ ] T029 [US8] Stage 1. Keep the Free hero and add the secondary Premium navigation, post-Features section and FAQ alignment from stage 1. Test Free and Premium destinations. Start at `web/src/app/pages/landing/landing.component.html` and cover the listed files.
- [X] T046 [US8] Update the post-Features Premium section with the approved benefit-led copy, a localized regional monthly price, renewal and cancellation terms, and a secondary link to `/premium`. Reuse the public offer endpoint after browser render. Verify BRL and USD, offer failure, the Free hero action and localized navigation at 320 and 390 CSS pixels. Update all three translation catalogs.
- [X] T030 [US8] Stage 2. Register localized public /premium via lazy loadComponent and implement stage 2 with the shared offer, terms, comparison, five answers and Free exit. Keep the landing-only prerender and existing indexing rules. Start at `web/src/app/pages/routing.modules.ts` and cover the listed files.
- [X] T031 [US8] Stage 3. Build the stage 3 inline offer over T016. Handle loading, changed terms, unavailable offers and rapid repeated clicks. Keep details optional and restore focus. Start at `web/src/app/shared/premium-offer/premium-offer.component.ts` and cover the listed files.
- [ ] T032 [US8] Stage 4. Wire stage 4 to the existing panel and both game surfaces. Keep all eligible queue and free actions, retain drafts before leaving and test both zero-balance and network-error states. Start at `web/src/app/pages/home/components/sparks-panel/sparks-panel.component.html` and cover the listed files.
- [ ] T033 [US8] Stage 5. Carry a validated purchase intent through stage 5 including Google, signup, email verification and password recovery. Recheck eligibility once. Test session expiry, wrong user, ticket and Free intents. Start at `web/src/app/pages/auth/auth.component.ts` and cover the listed files.
- [ ] T034 [US8] Stage 6. Add authenticated /premium/return per stage 6. Reconcile via the backend after redirects, interrupted sessions and reopened tabs. Test late events, canceled attempts, restoration without auto-send and unavailable campaigns. Start at `web/src/app/pages/premium-return/premium-return.component.ts` and cover the listed files.
- [ ] T035 [US8] Stage 7. Complete T018 with the stage 7 action matrix. Refresh after portal return. Route reimbursement requests to the preselected Guild Mail category and test the payment states including disputed charges. Start at `web/src/app/pages/settings/settings.component.html` and cover the listed files.
- [ ] T036 [US8] Stage 8. Use stage 8 for a non-blocking renewal warning and portal retry. Test dismissal, recovery and exhaustion against T019. Keep initial payment processing distinct. Start at `web/src/app/pages/home/home.component.html` and cover the listed files.
- [ ] T037 [US8] Stage 9. Complete T012 and T022 with stage 9. Verify separate Free and Premium controls, freshness and settings feedback, ticket data minimization and authorization. Keep payment execution in Stripe. Start at `web/src/app/pages/admin/admin/admin.component.html` and cover the listed files.

### Launch policy integration

- [ ] T038 [US1] Extend T002–T007 and `api/ei-back/Core/Application/UseCase/Sparks/Dtos/SparkDtos.cs` for FR-033–035. Test SC-015, exact expiry, lease release, earlier paid expiry, ties, monthly anchors and aggregate display in both the header and panel.
- [ ] T039 [US1] Implement FR-036–038 with T005 and `api/ei-back/Core/Domain/Entity/SparkQueueRequest.cs`. Rank Premium, first grants and Free refills in that order. Preserve entry order within each class, record closure reasons and recheck under lock. Test SC-016, suspension entry, depleted upgrades, downgrade, single-class traffic and a queue delivery racing payment.
- [X] T040 [US2] Extend T008–T010 and `api/ei-back/Infrastructure/Services/SparkCycleWorker.cs` with FR-039–044. Test SC-017, staggered renewals, earlier Free commitments, prospective awards, stale readings, retries, duplicate alerts and deferred restorations. Verify no double counting at Free renewal or manual reset. Reuse QueueIntervalMinutes (60 by default), check before distribution and keep monitoring during blocks. Test the two-interval stale boundary and manual refresh independence.
- [X] T041 [US3] Apply T040 to T011–T012 and `web/src/app/pages/admin/premium-sparks/premium-sparks.component.ts`. Test default values, bounds, USD rounding, sample size, no data, stale data and actual utilization excluding refunded or disputed periods. Wire “Check coverage now” to an Admin-only provider refresh. Test timestamp, failure feedback, access denial and recovery without triggering queue distribution.
- [ ] T042 [US5] Apply FR-045–046 to T023–T024 in `web/src/app/pages/admin/support-tickets/admin-support-tickets.component.ts` and linked API tasks. Verify day-seven cutoff, repeat purchase, late review, changed usage, duplicate charge, pending reservation and open dispute routing.
- [ ] T043 [US6] Extend T025 in `api/ei-back/Core/Application/Service/Subscription/SubscriptionLifecycleService.cs` for FR-047. Test SC-018 including expiry during dispute, deferred restoration, replay, no renewed billing and preserved unrelated periods.
- [ ] T044 [US8] Apply FR-048 to T015–T017 and T034 in `web/src/app/pages/premium-return/premium-return.component.ts` and related offer services. Test cache expiry, changed terms, authentication delays and delayed payment confirmation.

### Mandatory mobile-first acceptance

- [ ] T045 [US8] Apply the English and mobile-first rules in `AGENTS.md` from the start of every UI task. Before sign-off audit changed identifiers, comments and routes. Verify `/premium/return` across Stripe redirects, guards and all locales. Exercise all nine stages including Admin and hosted handoffs at 320 and 390 CSS pixels, then tablet and desktop. Check SC-019 in both themes, player locales and English Admin, including loading, empty, error and virtual keyboard states. Fix layout failures, retest and attach mobile screenshots. Record any unverified cases.

### Polish

- [ ] T013 [Polish] Inspect and update affected guidance for eligibility, monitoring, recovery, purchase navigation and administration. Verify examples against delivered behavior and run validation. Start at `AGENTS.md` and cover all paths listed for this task.

## Execution order

Run setup and foundations before story work. Include T038–T044 with their referenced story tasks, completing T040 before T041. Integrate all stories before running T013.

## Validation

| Check | Command or action | Expected |
|---|---|---|
| API from root | `dotnet build api/ei-back.Tests/ei-back.Tests.csproj -c Release` then `dotnet test api/ei-back.Tests/ei-back.Tests.csproj -c Release` | Pass. Use VERIFICATION_TEST_CONNECTION only with an isolated migrated database. Record skips. |
| Web from web/ | `npm ci`, `npx tsc --project tsconfig.app.json --noEmit`, `npm test -- --watch=false --browsers=ChromeHeadless`, `npm audit --audit-level=high` | Required checks pass |
| Build from web/ | Set SITE_URL=http://localhost:8000 and API_URL=http://localhost:8080. Run `npm run build` then `node scripts/verify-seo-output.mjs` with the same SITE_URL | All locales build and SEO passes |
| Regional pricing | Simulate BR, other, unknown and unavailable lookups, cache hits, IP changes before Checkout and travel before renewal. | SC-005 passes. No IPinfo token reaches the browser. Cache hits avoid another lookup. |
| Product | Exercise US1–US8 with simulated payments, refunds, disputes, balances, private tickets and email capture. | SC-001 through SC-019 pass, Admin stays English and player drafts survive queue interaction |
| Screens | Walk all six origins and nine stages. Inspect both themes, all three locales, keyboard focus and mobile and desktop layouts. Capture screenshots. | Price and primary action fit the first mobile offer view. Free actions work. No duplicate Checkout, lost draft, unauthorized action or automatic turn. |

## Implementation verification

- Applied the complete EF migration chain to a disposable PostgreSQL 16 database. The API suite passed 284 tests on the migrated database.
- Validated production Compose with placeholder values. No production services or Stripe live resources were changed.
- Verified localized production build and SEO for en, pt-BR and es. The build warned about initial bundle size and the Portuguese locale data fallback.
- Reviewed the public offer at 320 and 390 CSS pixels and on tablet and desktop with simulated BRL and USD offers. Checked both themes and all three locales. Also captured authentication, Settings, the confirmed return and Premium Admin at 320 pixels. See the session's premium-layout screenshots and layout-checks.json.
- The Stripe connector found no active prices in the WildForges sandbox. Account-level settings, hosted Checkout and portal on mobile, end-to-end webhooks, card eligibility, the descriptor and recovery invoice adjustments remain unverified. Do not enable live Checkout until these and the commercial launch checks in the API README are complete.
- Full nine-stage mobile acceptance remains open. The virtual keyboard, all authenticated edge states and the Stripe-hosted pages still require walkthroughs.
- The required npm audit found critical Vite advisories in the preexisting Angular build dependency tree. No dependency versions were changed as part of this feature.
- The final Angular suite passed 369 tests, and TypeScript and the final localized build and SEO validation passed.
