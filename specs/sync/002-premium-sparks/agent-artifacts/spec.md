# Premium Sparks

**ID** 002-premium-sparks · Created 2026-12-19 · Launch rules defined 2026-12-20
**Source** User decisions and delegated launch policies through 2026-12-20. Public Brazilian fee estimates reviewed on 2026-12-19.

## Overview

Subscribers receive guaranteed monthly Sparks and priority for extra free requests. Players share spending rules. Paid capacity follows active subscriptions. Monitoring guides OpenRouter credit purchases and protects paid play during deficits.

## User scenarios

### US1 — Use a monthly allowance and request extras (P1)

The guaranteed allowance is the core subscription benefit. Independently test with a paid period, controlled clock and Free queue.

1. **Given** Free distribution is closed, **When** a paid month starts in either pricing region, **Then** all 750 Sparks are available immediately without waiting.
2. **Given** a January 15 to February 15 period with 300 unused Sparks, **When** it ends, **Then** the 300 expire and only a new paid period earns another allowance.
3. **Given** an exhausted allowance, **When** a subscriber queues for extras, **Then** the request receives priority and the refill expires 24 hours after actual delivery.
4. **Given** a refill consumed in two hours, **When** the player requests again, **Then** eligibility is evaluated immediately under Free availability rules.
5. **Given** IPinfo resolves the player's IP to BR, **When** the offer appears, **Then** it displays BRL 39.90/month before the subscription click.
6. **Given** another country, an unknown country or an unavailable lookup with no valid cache entry, **When** the offer appears, **Then** it displays USD 7.99/month with identical benefits.
7. **Given** a displayed offer, **When** the player clicks Subscribe after a network change, **Then** Stripe-hosted Checkout uses the displayed amount and currency.
8. **Given** an existing BRL or USD subscription, **When** renewal occurs abroad or during an IPinfo outage, **Then** renewal retains the original currency.

### US2 — Protect paid play and alert administrators (P1)

Operators need time to purchase credits. Independently simulate active subscriptions, outstanding grants and provider balances with captured email.

1. **Given** 100 active subscriptions across both pricing regions, **When** demand is 70%, **Then** contracted capacity is 75,000 Sparks and monthly projection is 52,500. Each subscriber retains the full 750-Spark entitlement.
2. **Given** sufficient coverage within the warning margin, **When** assessed, **Then** administrators receive a preventive warning and Free distribution follows its own rules.
3. **Given** a confirmed shortfall, **When** distribution runs, **Then** administrators receive a purchase alert, neither profile receives new free grants and existing balances remain usable.
4. **Given** restored coverage, **When** confirmed, **Then** the Premium restriction clears automatically and independent Free restrictions still apply.

### US3 — Manage capacity separately (P2)

Administrators need distinct views of discretionary distribution and paid commitments. Test each view with sample data.

1. **Given** a subscriber received a free refill, **When** inspecting Free capacity, **Then** only the refill counts against Free.
2. **Given** fixed subscriptions, **When** an administrator changes demand or margin, **Then** projection or warning threshold changes while contracted capacity stays fixed.

### US4 — Manage or recover an existing subscription (P1)

Players keep the full benefit of paid time. Test independently with a sandbox subscription, controlled renewal dates and verified events.

1. **Given** an unauthenticated visitor viewing the offer, **When** subscribing, **Then** require game login or registration before Checkout. Charge immediately with no trial and renew monthly.
2. **Given** a signed-in subscriber, **When** opening subscription management in Settings, **Then** open their Stripe Customer Portal through a temporary session without a separate Stripe account login.
3. **Given** cancellation scheduled during a paid month, **When** the player reverses it before expiry, **Then** renewal continues without another immediate grant. Otherwise benefits end at expiry.
4. **Given** a February 10 renewal failure, **When** recovered February 14, **Then** grant exactly 750 Sparks on recovery, with expiry and next renewal March 14. Verify a single effective monthly charge including any invoice adjustments.
5. **Given** exhausted retries, **When** Stripe cancels the subscription, **Then** the player stays Free and can subscribe again through Checkout.

### US5 — Request a refund through Guild Mail (P2)

Players need a private channel to discuss a charge with an administrator. Test with two player accounts and an administrator using existing support tickets.

1. **Given** a signed-in player, **When** they submit a refund request under Payments and subscriptions in Guild Mail, **Then** the request appears in their private ticket history and the administrative support queue without issuing a refund or canceling their subscription.
2. **Given** two refund requests, **When** an administrator reviews and replies to one, **Then** only that ticket receives the response and the other remains available for independent review.
3. **Given** a first Premium purchase with zero, partial or full allowance usage, **When** the player requests a refund on day seven without giving a reason, **Then** the entire payment qualifies even if administrative review occurs later.

4. **Given** an automatic renewal and a request within seven calendar days, **When** the new monthly grant has zero consumption, **Then** the renewal qualifies for a full refund even if free Sparks were spent.
5. **Given** an approved ticket, **When** Stripe confirms a full refund of the current legitimate monthly charge, **Then** end Premium immediately under FR-024. Refunding a duplicate charge preserves the legitimate subscription.

### US6 — Handle bank disputes (P2)

Administrators decide each case individually. Test with an active subscription and simulated dispute events.

1. **Given** an active disputed grant, **When** the bank opens a formal dispute, **Then** block that grant, suspend its benefits, stop future renewals for the affected subscription and notify administrators while retaining Free access.
2. **Given** a suspended subscription, **When** WildForges wins, **Then** restore benefits still owed. **When** the administrator accepts or loses, **Then** terminate the affected subscription.

### US7 — Receive subscription updates (P2)

Players need actionable notices without duplicate reminders. Test with a controlled clock and captured deliveries.

1. **Given** a failed renewal, **When** recovery succeeds on day eight, **Then** the game sends the initial suspension and day-seven notices, confirms restoration with 750 Sparks and suppresses the day-twelve reminder.
2. **Given** uninterrupted delinquency, **When** recovery remains active through day twelve, **Then** send both scheduled reminders and confirm termination if retries are exhausted.

### US8 — Buy from discovery or play and return safely (P1)

Visitors can compare both plans and players can resume an interrupted action. Test with server-controlled offer and subscription states across all six origins.

1. **Given** public entry from the landing page or an external link, **When** the visitor subscribes and completes authentication, **Then** the same offer continues to Checkout without another plan selection.
2. **Given** a Free player in Settings, the balance panel, an empty-balance interruption or the waitlist, **When** selecting the displayed paid offer, **Then** open Checkout directly. Viewing details remains optional.
3. **Given** an unsent action or unfinished character, **When** the player abandons Checkout or returns after activation, **Then** restore the correct draft and step without executing an action.
4. **Given** pending confirmation, **When** the return page refreshes, **Then** remain in reconciliation until the server resolves the state and never create a second charge.
5. **Given** an existing subscriber, **When** reaching a purchase entry, **Then** show the relevant management or recovery path.

### Edge cases

- The current Premium role exempts gameplay and provides no record of payment. Free status selects a single active grant. Upgrades and renewals may overlap valid grants or queued requests.
- Current request classification checks initial grant history. A subscriber without Free history still needs a refill when requesting extras.
- Failed provider observations cannot establish recovery. Demand can exceed forecast while paid balances remain. Alerts alone cannot guarantee provider funding.

## Purchase journey and screen decisions

The user selected a public Premium page plus direct in-game offers. The following nine design decisions were delegated on 2026-12-20. They are the implementation baseline. Portuguese strings below are proposed source copy for review, with equivalent player content in English and Spanish. No conversion lift or traffic distribution has been measured.

### 1. Existing landing page — discover Premium

Preserve the current Free acquisition path, account creation and dynamic initial allocation. Keep “Request free Sparks” as the hero's primary action. Retain the Premium navigation link on desktop and mobile. After Features and before Development, show the benefits, a single regional monthly price, renewal and cancellation terms, and a secondary action to the localized public Premium route.

> **Continue sua aventura com 750 Sparks por mês**\
> Receba 750 Sparks garantidos todo mês e tenha prioridade na fila de recargas gratuitas quando disponíveis.\
> **R$ 39,90 por mês**\
> Renovação mensal automática. Cancele quando quiser.\
> **Ver o plano Premium**

Resolve the landing price in the browser after the first render through the same public offer endpoint used by `/premium`. Apply FR-011, including the USD fallback on an unknown country or IPinfo failure. Keep prerendering independent of the visitor's IP. If the offer endpoint fails, omit the price and preserve the Premium link and Free actions. The link opens `/premium` for plan details and purchase.

### 2. Public /premium — understand and choose

Serve direct visits, campaign links, the landing page and contextual details without a login wall. Use existing localized navigation, dark fantasy styling and accessible light/dark tokens. Keep the initial mobile viewport focused on the benefit, exact regional monthly price and one primary action. Use the same offer and availability checks as the in-game component.

> **750 Sparks por mês para continuar sua aventura**\
> Use sua franquia quando quiser durante o mês. Se acabar, peça recargas gratuitas com prioridade na fila, conforme a disponibilidade.\
> **R$ 39,90/mês** · **Assinar Premium**\
> Cobrança imediata no cartão de crédito. Renovação mensal automática. Cancele nas configurações e use os benefícios até o fim do período pago.

Substitute USD 7.99 outside BR using FR-011. Include a secondary “Jogar grátis” path to the existing Free entry for visitors and “Voltar ao jogo” for signed-in players. Explain sign-in before checkout for guests. Keep Terms and Privacy accessible near purchase. Show the approved statement name once validated.

Below the offer compare Free and Premium in a compact table or stacked mobile rows. Free grants depend on availability and last 24 hours. Premium guarantees 750 per individual month without carryover. Extra free grants expire after 24 hours for either plan, with queue priority for subscribers. Show a concrete example of shared costs (one Spark to create, one for the opening scene, one per subsequent turn). Never promise 750 complete adventures or unlimited turns.

Use five short expandable answers covering how Sparks are spent, expiry, exhausted allowance, cancellation and refunds. State the different seven-day rules for first purchase and renewal, with a Guild Mail link. Repeat the same action at the end. Omit invented testimonials, countdowns and unsupported savings claims.

### 3. Shared contextual offer — buy in place

Use a compact inline offer within the current panel or Settings. One benefit-led heading, current monthly price, 750 guaranteed Sparks, queue priority, expiry, renewal and cancellation terms, one “Assinar Premium” button, and a secondary “Ver todos os benefícios” link. The details link preserves origin and draft through /premium. An eligible signed-in player goes directly to hosted Checkout. Keep dismiss/back available and restore keyboard focus on return. Do not stack dialogs.

While resolving price show “Consultando preço…” with purchasing unavailable. Apply FR-011 when IP lookup fails. If the offer service itself fails, keep Free actions available and show “Tentar novamente”. Prevent double submission. If the approved offer cannot be honored, show the revised terms and require a new click before redirect.

### 4. Sparks panel — preserve the free choice

| Trigger | Player-facing message | Actions |
|---|---|---|
| Voluntarily inspect positive Free balance | “Jogue no seu ritmo com 750 Sparks por mês.” | Keep balance and expiry first. Compact offer below. No automatic sales dialog during play. |
| Empty balance during a turn | “Sua aventura ainda não terminou.” | Preserve typed action. Show available Free request and direct paid offer. |
| Character setup, suggestion or first scene blocked | “Continue criando sua aventura.” | Keep form values and current step. Offer Free request when eligible and paid alternative. |
| Queue offered | “Sem Sparks disponíveis agora. Você pode entrar na fila ou assinar o Premium.” | Keep join and decline controls alongside the offer. |
| Already waiting | “Você está na fila. Avisaremos por e-mail quando seus Sparks chegarem.” | Keep queue status, dismiss and optional paid action. Viewing or abandoning the offer never changes queue membership. |
| Active Premium, including scheduled cancellation | Show available balance, expiry and eligible refill status | Provide management access. Never pitch another subscription. |

Use API eligibility and distinguish unavailable grants from network errors. Apply FR-033–038 for combined balances, priority and requests after purchase.

### 5. Authentication — resume the original intent

From /premium, guests choosing Subscribe see the existing login with “Entre para assinar o Premium”, the selected price, Google and local sign-in, and the existing signup option. Keep the plan, displayed offer, locale and safe internal origin through signup, Google linking, required terms, email verification, login and password recovery where applicable. Preserve existing ticket and Free-only links independently.

Resume hosted Checkout once after successful authentication when price and eligibility still match. If already subscribed or recovering, open the appropriate Settings state. Admin accounts retain their existing exemption. A visit to /premium alone never starts payment. Reject arbitrary return URLs. Never transfer a campaign, draft or payment to a different account.

### 6. Checkout return — reconcile and resume

Use one localized, authenticated return screen at /premium/return. Save the origin and account-scoped draft before leaving the app, including a route through full offer details. Restore only to its owner. Never include draft text in URLs or send it to Stripe. If the session expires, sign in and resume reconciliation without creating another Checkout.

| Server-confirmed state | Message and action |
|---|---|
| Processing or unknown | “Estamos confirmando seu pagamento.” Refresh status automatically for a bounded interval, then offer “Verificar novamente”, return to game and Guild Mail. Prevent a second payment while unresolved. |
| Active and allowance issued | “Premium ativado. Você recebeu 750 Sparks.” Show expiry and “Continuar aventura”, “Retomar criação”, “Voltar às configurações” or “Ir para o jogo” according to origin. |
| Checkout abandoned or canceled before purchase | Restore the prior screen with its Free controls and draft. For public entry return to /premium. Never interpret abandonment as canceling an existing plan. |
| Confirmed failed or expired attempt | “Não foi possível concluir a assinatura.” Offer a fresh attempt after eligibility and price checks or return to origin. |

Browser parameters alone never prove payment. Reconcile after reload, back navigation, a late webhook or return from another tab. If Checkout closes without redirect, refresh status on next app visit. Never auto-submit a draft or charge a Spark on restoration. Fallback to Home when an adventure is unavailable.

### 7. Settings — Minha assinatura

Add a section to the existing Settings drawer. Show plan and status first, contracted price and currency, appropriate date, allowance remaining and expiry when applicable. Hide unavailable dates. Return from the portal to this section and refresh server state.

| State | Primary action and explanation |
|---|---|
| Free or ended | Shared offer with “Assinar Premium” or “Assinar novamente” and current regional price |
| Active | “Gerenciar assinatura” opens the portal for card details, invoices and cancellation. Show next renewal. |
| Cancellation scheduled | “Manter assinatura” opens the portal. Display final benefit date and confirm reversal only after reconciliation. |
| Renewal pending | “Regularizar pagamento” opens the portal. Explain temporary Free status and retained adventures. |
| Under dispute | Explain the affected suspension and link to Guild Mail. Do not invite another purchase for the disputed subscription. |

For relevant charges, “Solicitar reembolso” opens a private Guild Mail ticket with Payments and subscriptions selected. Summarize the applicable policy and keep cancellation separate. Never collect card details in Guild Mail.

### 8. Payment recovery — contextual notice

For failed renewals, show one non-blocking notice on Home and persistent details in Settings. Suggested text: “Não conseguimos renovar o Premium. Você pode continuar jogando com Sparks gratuitos enquanto regulariza o pagamento.” Link “Regularizar pagamento” to the portal. Allow dismissing the Home notice for the session. Keep the existing email cadence. Do not show this warning for a first payment still processing.

After confirmed recovery clear the warning, show the new expiry and 750-Spark grant. After exhaustion show Free status and the re-subscription path. If the portal is unavailable keep play accessible, offer retry and Guild Mail.

### 9. Administration — existing Admin drawer

- **Free Sparks** retains cycle actions and queue controls. Show the reason when Premium coverage suspends new free grants, including subscriber refills. Distinguish the automatic Premium recovery from a separate Free reset.
- **Premium Sparks** shows coverage state, last observation, active benefit count, 750 per subscription, contracted and projected capacity, outstanding needs and estimated shortfall. Expose demand factor and preventive margin with recalculated preview, save feedback and stale/unavailable states. No paid cycle reset.
- **Support tickets** adds the Payments and subscriptions filter. Show only the relevant payment date, request date, paid grant usage and refund status required for review through authorized data. Financial decisions remain in Stripe Dashboard. Keep the existing Users directory and role controls separate from paid entitlement.
- Keep Admin in English with existing guards. Support loading, error, empty and retry states. Never expose private adventures, raw payment credentials or provider secrets.

### Validation hypotheses

Check that cold visitors can still start Free and motivated players can subscribe without losing a draft. Compare direct contextual purchase with opening full details first using walkthroughs. Future conversion analysis should distinguish offer origin, authenticated Checkout starts, confirmed subscriptions and returns to play. Analytics tooling and experiments require separate scope.

## Requirements

### Functional requirements

- **FR-001** Grant 750 Sparks once per paid month independently of Free capacity. Expire unused monthly Sparks at individual period end without carryover.
- **FR-002** Apply shared Spark charges for character suggestions, adventure creation, first scene and later turns. Preserve successful-operation debits, failure release and replay protection.
- **FR-003** Allow subscribers with depleted balances to request Free refills subject to availability with waiting-list priority. Free initial grants and all free refills expire 24 hours from delivery, including queued deliveries.
- **FR-004** Charge free grants to Free capacity and account for paid allowances independently. Account for outstanding commitments without counting provider credits twice.
- **FR-005** Contracted capacity equals active paid subscriptions × monthly allowance. Projected monthly demand equals contracted capacity × administrator-configured demand factor. Preserve full individual entitlements.
- **FR-006** Monitor OpenRouter coverage against remaining projected needs with an independently configurable preventive margin. Distinguish normal, warning and confirmed deficit.
- **FR-007** During deficit suspend immediate and queued free grants including subscriber refills. Preserve issued balances, paid issuance and renewals. Automatically lift this restriction on confirmed recovery subject to Free controls.
- **FR-008** Reuse administrative recipients and email delivery for preventive and deficit notices. Communicate coverage, shortfall, estimated credit purchase and suspension when applicable.
- **FR-009** Retain Free administration for settings, cycles, queues and distribution. Provide separate Premium administration for active count, allowance, contracted capacity, projection, coverage and adjustable demand and margin.

- **FR-010** Offer one paid plan at launch, Premium. Charge BRL 39.90/month for IP country BR and USD 7.99/month otherwise. Both prices confer identical benefits.
- **FR-011** Resolve the player's IP through the IPinfo Lite API from the backend when preparing an offer. Keep credentials server-side and temporarily cache results per IP. Use USD on an unknown country or lookup failure. Display amount, currency and monthly cadence before the subscription click.
- **FR-012** Redirect to Stripe-hosted Checkout for a recurring subscription. Bind Checkout to the offer selected by the server. Keep its fixed amount and currency despite subsequent IP changes or automatic currency localization.
- **FR-013** Retain the contracted currency for all renewals regardless of location or lookup availability.
- **FR-014** Credit IPinfo with a link in the site or documentation per [IPinfo Lite attribution terms](https://ipinfo.io/lite).

- **FR-015** Use standard Stripe Payments and Billing with hosted Checkout. Authenticate in EI Dungeon before payment, associate the Stripe customer with the internal GUID, prevent concurrent duplicate subscriptions and grant only after verified payment. Charge immediately and renew automatically each month without a trial.
- **FR-016** Provide a subscription summary and authenticated Customer Portal access in Settings for payment and billing details, invoices and cancellation. Keep the portal available during recovery.
- **FR-017** Voluntary cancellation stops the next renewal and is reversible until paid term end. Preserve full benefits, priority and capacity accounting until then. Cancellation does not initiate a refund.
- **FR-018** On failed renewal apply Free rules immediately. No new paid grant, priority or active paid capacity while pending. Preserve adventures and unexpired free grants. Allow normal Free requests. Configure Smart Retries for up to eight additional attempts over 14 days, subject to issuer restrictions.
- **FR-019** On confirmed recovery restore Premium for a full month, reset the renewal anchor to recovery and grant 750 once. Automatically cancel after exhausted retries. Allow a new subscription after cancellation.
- **FR-020** Adopt Free Threshold Monitoring for WildForges, an individual in Brazil launching a first product. Validate domestic and international tax obligations before commercial launch. Monitoring excludes the home country and does not establish tax liability or collect taxes.

- **FR-021** Centralize player refund requests in Guild Mail under Payments and subscriptions. Use existing private ticket conversations for individual administrative review. Submission alone must never trigger reimbursement, cancellation or a Spark adjustment.
- **FR-022** For the first Premium purchase in either pricing region, honor a full refund requested within seven calendar days of purchase. Use the request date for eligibility. Require no justification and apply no deduction or rejection based on Sparks consumed. Preserve any more favorable applicable rights.

- **FR-023** Honor a full refund for automatic renewals requested within seven calendar days if no Spark from that renewal grant was consumed. Evaluate the specific grant independently of free or earlier grants. Preserve applicable rights and individual review outside the standard rule.
- **FR-024** Administrators issue approved refunds in Stripe Dashboard. On verified full refund of the current monthly payment, immediately end the affected subscription and future billing, remove priority, revoke its remaining grant, restore Free status and update Premium capacity. Preserve adventures, characters, history and valid free grants. Never create Spark debt. Exclude duplicate-charge corrections from revocation.
- **FR-025** Offer credit card payment. Configure the requested statement descriptor `WILDFORGES EI DUNGEON` subject to Stripe approval.
- **FR-026** Stripe sends initial and recurring payment receipts and refund receipts. Disable upcoming renewal and expiring card notices and avoid duplicating game-managed failure emails.
- **FR-027** EI Dungeon sends Premium welcome, scheduled cancellation, reversal, termination, failed renewal with suspension, and recovery notices. Remind on days 7 and 12 after failure only while recovery is active. Stop pending reminders on resolution. Use the shared localized HTML and plain-text templates. Keep refund correspondence in Guild Mail and administrative capacity alerts in EI Dungeon.
- **FR-028** For an open bank dispute suspend benefits and block Sparks attributable to the disputed charge, stop renewals of the affected subscription and email administrators. Preserve the account and Free access. Administrators decide whether to accept or defend in Stripe Dashboard. Restore owed benefits on a win and terminate the affected subscription on acceptance or loss. No automatic defense or account ban.

- **FR-029** Implement stages 1–4 of the purchase journey with one public offer and shared contextual offers across six origins. Keep the regional price visible before purchase, preserve all eligible Free actions and suppress duplicate offers.
- **FR-030** Implement stages 5–6 with authenticated continuation, safe same-account draft restoration, server-confirmed status and origin-specific return.
- **FR-031** Implement stages 7–8 with state-specific subscription management, recovery, portal and support actions.
- **FR-032** Implement stage 9 using the existing Admin boundaries. Keep all customer-facing screens keyboard-accessible, responsive and localized in English, Brazilian Portuguese and Spanish. Preserve current themes and landing-only prerendering.
- **FR-049** Design every screen and state mobile-first, including Admin, authentication, panels, tables, checkout return, dialogs and errors. Adapt to larger screens progressively. Verify hosted Stripe handoffs on mobile. Use English identifiers, comments and route segments. Preserve locale prefixes with the same `/premium/return` path in navigation, Stripe return URLs, guards and tests.

## Launch policies delegated on 2026-12-20

These are launch decisions made under delegation. Queue priority follows the user's explicit order. The demand factor and margin are initial operating choices, not measurements. There are no existing Premium users in production. Preserve Free history, reservations, queue order and Admin exemptions. Paid access follows a verified entitlement, never a manual role assignment alone.

### Balances and individual periods

- **FR-033** Allow valid grants to coexist. Show the sum of spendable Sparks in the header. In the panel, list each source, available amount and exact local expiry, marking the next lot to be consumed. Label any timer with the amount expiring. Spend earliest expiry first, then Free before Premium, then oldest issue time and stable grant ID. Exclude blocked, expired, revoked and already reserved units. At the expiry instant the lot is unavailable for new actions.
- **FR-034** Keep one active action reservation per player. Bind the debit and retry receipt to its original lot, including when another arrives. Honor a valid lease across natural expiry, release on failure, and never debit a replacement grant for an old action. No additional free request while any usable balance or active reservation remains. An upgrade with 20 unspent Free Sparks and 750 new paid Sparks shows 770. If Free expires first, spending one leaves 19 Free and 750 paid. If a 24-hour refill outlives a paid grant, spend the paid grant first.
- **FR-035** Use verified subscription period boundaries, with start inclusive and end exclusive, stored as instants and displayed locally. Preserve the monthly anchor across short months, e.g. January 31 → February 28 in a non-leap year → March 31. Successful recovery starts a new monthly anchor. Resolve late events against the applicable paid period without extending it on delivery or granting twice.

### Free distribution and priority

- **FR-036** For every distribution, rank eligible requests in strict order: (1) active Premium subscribers requesting extras, (2) first Free grants, (3) Free refills. Subscriber extras always use refill size. Preserve existing capacity, amount and control-line rules. An immediate allocation cannot jump a waiting queue.
- **FR-037** Within each class serve the earliest accepted entry first. Keep the original entry order across suspensions and worker restarts. Waiting time never changes priority class, even after 24 hours. Grant validity starts at delivery. Communicate priority without promising a wait time.
- **FR-038** Allow one outstanding offer or accepted request per player during distribution suspension. On actual paid grant issuance or restored balance, close any outstanding offer or waitlist entry without issuing free Sparks or sending a fulfillment email. Explain the closure in the player panel. Abandoned, failed and unconfirmed purchases keep the queue entry. A Free grant delivered first keeps its own expiry. Serialize paid issuance and distribution, recheck current eligibility before delivery and never duplicate either award. Reclassify a queued subscriber losing priority as Free without resetting entry order. Preserve valid initial grant history. After any delivered Free grant, subsequent requests are refills.

### Coverage and reporting

- **FR-039** Default demand to 75% based on the earlier business model and preventive margin to 20%. Admin may change demand from 1–100% and margin from 0–100%. Preview and apply immediately to projections only. Keep the configured positive USD cost per Spark independent of retail prices. Count ordinary paid periods with live benefits including scheduled cancellations and depleted grants. Exclude pending renewals, suspended, refunded and ended periods. Include any separately restored time only once.
- **FR-040** Keep contracted volume (750 × active subscriptions) and full-month forecast (contracted volume × demand factor) separate from outstanding coverage. Use each current grant's remaining obligation through its own expiry. For each active paid grant and each outstanding restoration (including deferred restorations) compute the greater of its active reserved amount and its unconsumed amount multiplied by the factor. Sum these results and round up once to whole Sparks (P). This conservative estimate applies demand to remaining stock, so heavy use in one account cannot erase another player's forecast. It never reduces the guaranteed amount. Replace expired periods individually, excluding future unpaid renewals. Display full unused paid exposure alongside P.
- **FR-041** Convert the latest OpenRouter balance to whole Sparks by rounding down USD balance divided by estimated USD unit cost. Deduct once all outstanding unexpired Free grants across cycles (including reserved units), live reservations outside counted grants and usage committed since the observation that is not reflected in it. Do not subtract previous spend already reflected in provider balance. The result is available coverage A. Keep the Free operational budget separate. Free rollover and reset must respect paid commitments without counting a commitment twice. Never give a new Free award that would take A below P. Apply that check atomically to each direct and queued award. A candidate that would cross the limit waits. Preserve all issued rights.
- **FR-042** Preventive target T = ceil(P × (1 + margin)). Confirmed deficit when A < P. Warning when P ≤ A < T. Normal when A ≥ T. At P = 0 show no projected demand and no ratio, with no Premium block for nonnegative A. Keep independent Free checks. Show minimum top-up as max(0, P − A) × unit cost and preventive top-up as max(0, T − A) × unit cost, each rounded up to USD cents. With 100 fresh subscriptions P = 56,250 and T = 67,500. With 20,000 paid Sparks consumed and no reservations P = 41,250 and T = 49,500. At A = 40,000 the shortfall is 1,250 Sparks.
- **FR-043** While paid obligations exist, check OpenRouter at first activation and on the Free queue cadence (shared QueueIntervalMinutes, default 60 minutes). Check before scheduled distribution, including while Free distribution is blocked or the queue is empty. Allow Admin to run “Check coverage now” from Premium Sparks. Apply the result immediately without advancing the queue, resetting Free or shifting the scheduled checks. Show the last successful observation time, status and any refresh failure. Recalculate locally on grant, spend, release, expiry, settings or entitlement changes. Only a confirmed reading may clear a deficit while obligations exist. Retain timestamped data after failure. Preserve the two-interval stale threshold (120 minutes by default) measured from the last successful observation. With paid obligations, pause new free awards at that threshold or when no initial reading exists. Report unknown coverage separately from confirmed deficit. Preserve paid issuance and play. When paid obligations end, defer to Free controls.
- **FR-044** Email administrators once on entering warning, deficit or stale blocking status, once every 24 hours during unresolved deficit or stale blocking and once on confirmed recovery. Deduplicate across retries. Include timestamp, current commitments, coverage, shortfall, top-up estimates when known and actual Free restrictions. Display these measures, full unused exposure, Free usage by profile and actual utilization of completed paid periods ending in the last 30 days (consumed paid units divided by issued paid units, excluding refunded or disputed periods). Show sample size and no-data state. No automatic tuning. Keep revenue and margin reporting out of the first release.

### Refund exceptions and dispute resolution

- **FR-045** Determine first purchase by the first successfully paid subscription on the internal account. A later subscription after termination follows the same commercial policy as renewals. Count seven calendar days from payment, with the next day as day one and requests through the end of day seven eligible, using America/Sao_Paulo for the operating cutoff. Preserve stronger local rights. Record time and paid-grant usage at request and at review. Do not freeze the account on submission. For renewal or repeat-purchase refunds, verify zero consumption through execution and recheck open reservations. If usage changed, refer to individual review. Never reduce first-purchase rights based on later usage.
- **FR-046** Outside the standard voluntary refund policy, review documented duplicate charges, failed delivery, material service outages, unauthorized payment and applicable consumer rights individually. Correct verified duplicate charges in full without affecting the valid period. Offer fulfillment or full reimbursement for confirmed nondelivery as applicable. Document reasons privately and communicate the outcome through Guild Mail. Simple change of mind outside the policy receives no routine refund, subject to applicable rights. Never automate denial or fraud penalties. Review partial adjustments manually without treating them as full refunds. Check for an open dispute before a Dashboard refund.
- **FR-047** When a dispute suspends a current paid period, record the unused paid balance and unexpired time at suspension. On a win restore only those unused units and remaining duration from resolution, even if the original expiry passed. Reinstate priority for that duration. No new 750-Spark grant or retroactive debit. Never restart stopped billing without explicit customer action. If an independently paid period overlaps, append the restored duration after it with the recorded balance and reserve that obligation immediately. Keep restored obligations distinct from newly sold volume. For an already expired disputed period restore no expired time. Loss or acceptance closes only the affected entitlement. Preserve unrelated paid periods, free grants and gameplay history. Deduplicate all resolution events.
- **FR-048** Cache successful IP country lookups for 24 hours per IP and retain the server-selected offer for 30 minutes. On expiry revalidate the price and ask again only if terms change. Preserve original contract currency at renewal. Keep browser reconciliation bounded to 60 seconds before offering manual status refresh. A timeout never authorizes another charge.

### Key entities

- Subscription and paid period establish eligibility, quantity and expiry.
- Spark grants track origin, amount, consumption, reservations and expiry. Free grants retain their funding cycle.
- Queue requests represent pending Free allocations. Coverage relates provider observations to commitments and forecast settings.

## Success criteria

- **SC-001** Every paid test period earns exactly 750 Sparks with zero monthly carryover.
- **SC-002** All free grants expire 24 hours after delivery. Paid grants consume zero Free capacity.
- **SC-003** Zero new free grants reach either profile during confirmed deficit. All valid paid allowances remain eligible for use.
- **SC-004** All three coverage states match agreed examples. Both alert conditions produce actionable notices. Recovery requires zero Premium resets.
- **SC-005** All BR, other, unknown and unavailable cases match FR-010–013 from offer through Checkout. Zero currency changes occur on renewal after travel.

- **SC-006** All cancellation, reversal, pending, recovery and exhaustion fixtures match US4. Duplicate notifications produce zero additional entitlements or charges.

- **SC-007** Every test refund request reaches administrative review. Zero submissions change financial or entitlement state. Players can only access their own tickets.
- **SC-008** All timely first-purchase cases in BRL and USD with 0, 375 or 750 Sparks consumed qualify for 100% of the original payment, including requests reviewed after the window.

- **SC-009** All qualifying renewal samples receive full refund eligibility. A single spent renewal Spark falls outside that rule. Repeated refund confirmations produce no duplicate adjustments or negative balances.
- **SC-010** All three dispute outcomes preserve account access and affect only the relevant entitlements. Each distinct dispute opening triggers one administrative alert.
- **SC-011** All simulated renewal timelines produce exactly the applicable notices, with zero reminders after resolution and zero upcoming renewal or card expiration reminders.

- **SC-012** All six origins reach the intended offer. Each signed-in eligible contextual path needs one purchase action to reach Checkout. No required public-page detour.
- **SC-013** Every tested return preserves the owner's draft without replay, cross-account disclosure or a second checkout while unresolved. Every subscription state presents its corresponding action.
- **SC-014** In each locale and theme on mobile and desktop, the offer shows the price and purchase action without horizontal scrolling. All eligible free controls remain reachable. Every administrative action requires Admin access.

- **SC-015** Every overlap case debits exactly one lot in FR-033 order. No duplicate refill or premature expiry occurs across renewal, payment and queue races.
- **SC-016** Given two Free refills waiting over 24 hours, one newer initial grant and three later Premium requests, with sufficient capacity for all, deliver the three Premium requests first, then the initial grant, then the two Free refills in entry order. Verify order within each class across batches.
- **SC-017** For FR-041 coverage A and P = 41,250, T = 49,500, test A = 41,249 (deficit), 41,250 (warning), 49,499 (warning) and 49,500 (normal). Test a stale reading, zero obligations and recovery without resetting Free. With a valid 10:00 reading, a failed 11:00 check alone does not trigger the stale block. At 12:00 without a fresh reading it applies. A successful Admin refresh at 12:05 restores eligible coverage immediately without distributing early or moving the 13:00 check.
- **SC-018** A won dispute with 123 unused Sparks and three days remaining restores exactly 123 Sparks for three days once. A payment made after termination uses the repeat-purchase policy.

- **SC-019** At 320 and 390 CSS pixels wide, every affected screen and dialog remains readable without clipping, overlapping controls or page-wide horizontal scrolling. Touch and keyboard users can reach all actions, including while editing with the virtual keyboard open. Verify long localized labels, both themes, English-only Admin, tablet and desktop layouts. Capture mobile evidence.

## Stripe cost assumptions (Brazil, 2026-12-19)

Public standard pay-as-you-go estimates for successful card payments. Confirm account pricing before launch. These figures inform planning only.

| Item | Cost assumption |
|---|---|
| [Payments](https://stripe.com/br/payments/pricing) | 3.99% + BRL 0.39 per domestic payment, plus 2 percentage points for international cards. Card origin determines the surcharge independently of offer IP. Hosted Checkout included. |
| [Billing](https://stripe.com/br/billing/pricing) | 0.7% of billing volume. Recurring billing, portal, Smart Retries and recovery automations included. No separate per-retry charge assumed. |
| [Monitoring](https://docs.stripe.com/tax/monitoring) | Free threshold monitoring only. No separate webhook or sandbox fee identified. |
| Domestic example | BRL 39.90 × 4.69% + BRL 0.39 ≈ BRL 2.26, leaving BRL 37.64. |
| Eligible international example | USD 7.99 × illustrative BRL 5.50/USD ≈ BRL 43.95. At 6.69% + BRL 0.39, fees ≈ BRL 3.33, leaving ≈ BRL 40.62. Actual FX, rounding and eligibility can vary. Both examples exclude taxes and game expenses. |
| [Card refund](https://stripe.com/br/pricing) | No additional issuance fee. Original processing and currency conversion fees are retained. |
| [Formal card dispute](https://docs.stripe.com/disputes/how-disputes-work) | Debit disputed principal plus BRL 55 generally nonrefundable. Manual countering costs another BRL 55, returned along with principal on a win. Avoid a separate refund during an open dispute. |

## Out of scope

Global Premium distribution cycles, manual Premium reset, fixed subscriber caps, carryover, limiting paid use to projected demand and migration of historical Premium accounts. The user confirmed no Premium accounts in production.

## Rejected alternatives

| Option | Reason |
|---|---|
| Multiple paid tiers at launch | One offer simplifies the buying decision while actual usage and demand for larger allowances remain unknown. |
| Managed Payments | Brazil is outside supported business locations for this option. |
| Trial or continued paid benefits during delinquency | Free play already allows evaluation and consuming Sparks costs money. |
| Immediate voluntary termination or retaining the old renewal date after recovery | Preserve a full month of paid benefits. |
| Embedded or custom payment form | Hosted Checkout reduces payment UI work for a single plan. |
| Rely on Checkout localization alone | The player must see the matching price before clicking Subscribe. |
| Cloudflare or a local GeoIP database at launch | Traffic reaches Nginx directly and the API avoids maintaining a local database. |
| Common expiry date | An individual paid month gives each player the full period. |
| Deduct paid allowances from Free | Free scarcity could prevent fulfillment. |
| Fixed sales ceiling | Capacity follows active subscriptions. |
| Replicate Free cycle closure and reset | Paid access must continue during forecast deficits. |

## Assumptions and launch checks

- Task sequencing and new file paths are implementation proposals. Validate the delegated commercial refund policy against applicable consumer rights before launch. Preserve prior Free accounts and history.
- Validate credit card configuration, including whether other card types can be excluded, and the requested descriptor on the Brazilian account. No alternative descriptor has been approved.
- Verify [Brazilian currency restrictions](https://support.stripe.com/questions/transaction-declined-stripe-brazil-accounts?locale=pt-BR) and recurring USD support. Validate [pause and resumption eligibility](https://docs.stripe.com/billing/revenue-recovery/smart-retries/pause-on-payment-failure), account-wide settings, invoice credits and anchor reset in sandbox before rollout.
- IP country estimates the player's location, including VPN exit location. Monitor actual utilization and adjust forecast parameters manually. Provider funding remains an operational dependency.

## Dependencies

Stripe-hosted subscription Checkout and IPinfo Lite API. The server must use the player IP forwarded by the trusted Nginx proxy. Stripe payment confirmation must reach the backend independently of browser return.

Existing Free allocation and queue, gameplay reservations, OpenRouter observations and administrative email delivery.

## Implementation contracts

All paths under /api. GET subscription/offer => {token,currency:'BRL'|'USD',amount:3990|799,expiresAt} minor units. POST subscription/checkout {token,locale} => {url} or 409 updated offer. POST subscription/portal {locale} => {url}. GET subscription => {state:'Free'|'Processing'|'Active'|'Canceling'|'Pending'|'Disputed'|'Ended'|'Failed'|'Canceled'|'Restored',currency?,amount?,expiresAt?,remaining?,periodId?}. /premium/return?canceled=true for cancellation, portal returns /premium/return?portal=true. Spark status adds lots:[{id,kind:'Initial'|'Refill'|'Premium',balance,expiresAt,reserved}],premium:boolean,queueClosed:boolean. GET admin/premium-sparks, PUT {demand,margin}, POST admin/premium-sparks/check => {demand,margin,state,observedAt,refreshFailed,active,contracted,projected,unused,required,target,available,minimumUsd,preventiveUsd,freeByPremium,freeByFree,sampleSize,utilization,blocked} percent units, state Normal|Warning|Deficit|Unknown, nullable unavailable metrics. Free admin adds premiumBlocked:boolean. Support type Payments, optional periodId on creation, admin ticket detail payment?:{paidAt,requestedAt,usedAtRequest,usedNow,firstPurchase,withinWindow,reserved,disputed,refunded,periodId}.

Lot IDs identify paid periods. Existing queue fields and Free data remain intact. No legacy Premium backfill.
