# Feature Specification — Registration Terms and Privacy Policy

**ID** `001-registration-terms-and-privacy` · **Created** 2026-12-05 · **Status** Planned
**Source** EI Dungeon product discussion and verification on `origin/dev` at `6b07cdc`.

## Overview

Publish the Terms of Use and Privacy Policy as public application pages. Require one acceptance of the current Terms when a new beta account is created, through either email or Google. Store the accepted version and server timestamp on the account. Make the documents accessible after registration and distinguish Terms acceptance from access to the Privacy Policy.

## User scenarios

### US1 — Read the documents (P1)

A visitor or player can find and read the documents at any time. This delivers transparency independently of registration enforcement.

**Independent test** Open the links on the public landing page, signup, and authenticated Settings, then open both URLs directly while signed out.

1. **Given** a visitor without a session, **When** they follow a document link or open its localized URL, **Then** they can read it without signing in.
2. **Given** a signed-in player, **When** they reach the end of Settings, **Then** both documents are available from there.
3. **Given** a visitor using any supported language, **When** they open either document, **Then** the page displays the corresponding translation.

### US2 — Accept the Terms when creating an account (P2)

A new player reviews and explicitly accepts the Terms once. This can be verified through the registration screen and the API with the current release version.

**Independent test** Try email and Google account creation with omitted, stale, and current acceptance. Check persisted account state and repeat with an existing account.

1. **Given** an unchecked acceptance box on `/signup`, **When** a new player tries email or Google signup, **Then** the UI prevents submission and direct API attempts cannot create an account without valid acceptance.
2. **Given** a new player submitting the current version with explicit acceptance, **When** email or eligible Google signup succeeds, **Then** the account records that version and the server-generated UTC acceptance time in the creation transaction.
3. **Given** a new eligible Google identity on `/login`, **When** Google authentication completes, **Then** the user is directed to `/signup` before any local account or session is created.
4. **Given** an existing linked Google account or an older email account, **When** the player signs in, **Then** the current sign-in flow succeeds independently of the acceptance fields.
5. **Given** an existing account whose matching email has no Google link, or a new address Google cannot authoritatively verify, **When** the player attempts Google authentication, **Then** the existing explicit linking or email-signup guidance remains applicable.

## Functional requirements

- **FR-001** Serve Terms and Privacy from localized Angular content under public `/terms` and `/privacy` routes, with direct access supported in the deployment. Include links below the signup password confirmation, in the landing footer, and at the end of Settings.
- **FR-002** In `/signup`, place the initially unchecked Terms acceptance below Confirm password, followed by the separate Privacy Policy link and both signup actions. Retain the official Google Identity Services button and prevent its use for signup until the box is checked. Reading the Policy requires no checkbox.
- **FR-003** Treat the signup submission of the displayed Terms version as the explicit acceptance signal. On both account-creation paths, the API rejects omitted, blank, and stale values before account creation. Use the server as the authority for the current accepted version and UTC timestamp.
- **FR-004** Persist `AcceptedTermsVersion` and `TermsAcceptedAtUtc` on `User` atomically with account creation. The fields remain nullable for existing beta data. Preserve email verification and the existing Google challenge, provider email, and linking guarantees. Failed or declined signup leaves no new account or authenticated session.
- **FR-005** The Google action from `/login` carries no acceptance. Distinguish an eligible new Google user who needs to complete signup from an existing account that needs linking or an address that requires email verification. Let existing linked accounts sign in without accepting again. Keep the public website document URLs available for Google Auth Platform Branding.
- **FR-006** Publish copy based on verified data practices. Cover account data, Google login, support and email, gameplay data delivered to OpenRouter and the model provider, purpose, applicable retention and sharing, the responsible party and a contact for data requests. Align the Settings deletion message with what is removed from the active database and the handling of logs and backups.

## Success criteria

- **SC-001** Both documents open directly in all three supported languages and are linked at all three agreed locations.
- **SC-002** Every account created through either signup path has the current Terms version and a server-recorded time. Missing or stale acceptance yields no new account.
- **SC-003** Existing users can sign in and access the documents without a retroactive acceptance prompt.
- **SC-004** Published wording about gameplay processing and deletion matches the verified behavior and production settings.

## Scope exclusions

- Retroactive acceptance for beta accounts, repeat acceptance, acceptance history, and a separate acceptance table.
- Age verification or other age-related features, and any redesign of deletion, retention, or Google linking.
- Approval of final legal copy, changing provider privacy settings, and applying Google Console settings through application code.

## Rejected alternatives

| Option | Reason |
|---|---|
| A `terms_acceptances` table | This release records a single acceptance per account. |
| An API to serve the documents | The user selected localized content maintained in the web project. |
| A mandatory Privacy Policy checkbox or reliance on Google's consent screen | The agreed flow records explicit acceptance of EI Dungeon Terms in the game. The Policy is available for reading. |

## Assumptions

- Use `/terms` and `/privacy` as the route names proposed in the discussion. Preserve the current landing-only prerender strategy while verifying direct access to each localized route on the production web build.
- Maintain the displayed and enforced Terms versions in the front and API release respectively. Carry the exact displayed version on signup. The release must coordinate both values.
- Route a new eligible Google user from `/login` to `/signup` without passing the Google credential in the link. The user can select Google again after accepting.
- Final publication depends on the text being approved and on confirming the production key's providers, retention, training and region settings plus the backup retention period. The code confirms prompt contents and live database deletion. These facts alone do not establish external retention.
