# Repository Guidelines

This `AGENTS.md` is the source of repository guidance. If the user requests a change to `CLAUDE.md`, apply it here.

## Project Structure & Module Organization

EI Dungeon is an RPG application with AI-generated game responses. This monorepo contains two independently built applications:

- `api/ei-back/`: ASP.NET Core (.NET 9) API. `Core/Domain/` contains entities, `Core/Application/` contains use cases and services, `Infrastructure/` contains persistence and integrations, and `UserInterface/` contains controllers and hubs.
- `api/ei-back.Tests/`: backend tests; `api/docs/`: API integration documentation.
- `web/src/app/`: Angular application; `web/src/assets/`: static assets; `web/src/i18n/`: English, Brazilian Portuguese, and Spanish translations.
- `.github/workflows/`: active API and web container workflows. Module-level workflow copies are inactive references.
- `.github/workflows/deploy-production.yml`: manual/reusable SSH production deployment. Application-owned VPS configuration lives in sibling `../infra/apps/dungeon/` within the shared VM repository.
- `specs/`: feature specifications and tasks; `.agents/skills/`: repository skills.

Read [api/AGENTS.md](api/AGENTS.md) or [web/AGENTS.md](web/AGENTS.md) before designing, reviewing, or changing the corresponding module, including when starting from the repository root. Read both for work that spans both modules. For API work, also read `api/ARCHITECTURE.md` and the local, ignored `api/LOCAL_GUIDES.md` when present.

## Repository Skills

When the task matches a skill listed here or in an affected module's guide, read and apply the linked `SKILL.md` even without an explicit skill mention. Use the linked repository copy when a personal skill has the same name. Apply skill guidance within the repository's conventions and the task's scope.

- [ci-cd-and-automation](.agents/skills/ci-cd-and-automation/SKILL.md) for changes to GitHub Actions, build and publish pipelines, automated quality gates, or deployment workflows.

- [cro](.agents/skills/cro/SKILL.md) for conversion reviews of landing pages, subscription offers and purchase flows.
- [pricing](.agents/skills/pricing/SKILL.md) for subscription packaging, tier selection, allowances and pricing decisions.

## Stripe Integration

Use the [official Stripe plugin for Codex](https://docs.stripe.com/agents/plugin.md#codex) for work on the EI Dungeon Stripe integration. The plugin supplies Stripe-maintained skills and configures the [official Stripe MCP server](https://docs.stripe.com/mcp.md). Keep these instructions in this guide and use the skills supplied by the plugin.

If an attempt to use a Stripe skill or MCP tool fails, check whether the official Stripe plugin is installed and enabled and whether the requested skill or MCP server is available.

- If the plugin is not installed, tell the user what is missing and ask them to run `codex plugin add stripe@openai-curated` in the project directory. If the plugin is disabled, ask the user to enable it. If it is enabled and the skill or tool still does not appear, ask the user to reload Codex or start a new session, then retry.
- If the MCP server is available but requires authentication, direct the user to complete Stripe OAuth when prompted. Verify the connection again after authentication. Use a Stripe sandbox for integration development and testing.
- If plugin setup fails and the capabilities are still unavailable after a reload, explain the failure and offer the official manual fallback. Install the [Stripe skills](https://docs.stripe.com/skills.md) with `npx skills add https://docs.stripe.com -g -a codex`. If the Stripe MCP server is missing, add it with `codex mcp add stripe --url https://mcp.stripe.com` and authenticate with `codex mcp login stripe`. Keep standalone skills in the user's local Codex setup.

### Official Stripe plugin skills

The table covers four skills from the official Stripe plugin. The plugin includes other skills that are not documented here. Consult the plugin's skill descriptions when another Stripe workflow is relevant.

| Skill | When to use it |
| --- | --- |
| `stripe-best-practices` | Plan, build, test, or review a Stripe integration, including API selection, Checkout, Billing, Tax, API keys, webhooks, and sandbox strategy. |
| `stripe-implementation-planner` | Choose Stripe products and design a new integration or a major expansion. Use the official MCP planner with the business context before implementation. |
| `stripe-docs` | Find and verify Stripe documentation, API parameters, events, and integration examples. |
| `metronome` | Design, build, or review a Metronome integration for usage metering, contracts, credits, usage-based billing, or invoice synchronization with Stripe. |

## Codex Subagents

Use the repository's custom subagents when their expertise helps with investigation, implementation, or review:

- [backend](.codex/agents/backend.toml) for API, game rules, AI game master behavior, persistence, and streaming.
- [frontend](.codex/agents/frontend.toml) for the Angular application, API integration, landing pages, and SEO.
- [deploy](.codex/agents/deploy.toml) for CI/CD, image publishing, and deployment configuration.

Give each subagent a clear goal, the relevant repository guidance, and the paths it may edit. Run independent tasks in parallel when useful. For changes that span modules, agree on shared contracts before delegating edits, assign non-overlapping files, and verify the integrated result. Handle small, self-contained tasks directly when delegation adds little value.

Select the matching custom agent type when delegating; a task label alone does not select its profile. Each profile maps its responsibilities to the repository skills and requires loading only the skills applicable to the assignment. Module guides remain the source of project conventions. Investigation and review assignments are read-only unless implementation is authorized. Subagents share the workspace and must preserve other agents' and users' edits.

Require each handoff to summarize findings or changes, files changed, validation outcomes (including skipped checks and reasons), blockers, and cross-module follow-up. The parent agent owns integration and final verification. After changing a profile, validate its TOML and linked guidance, then exercise the custom agent with a small read-only task and inspect its evidence and tool activity; availability or a self-reported role alone does not validate behavior.

## Build, Test, and Development Commands

From the repository root:

```powershell
dotnet build api/ei-back.Tests/ei-back.Tests.csproj -c Release
dotnet test api/ei-back.Tests/ei-back.Tests.csproj -c Release
dotnet run --project api/ei-back/ei-back.csproj
```

From `web/`, run `npm ci` to install locked dependencies, `npm start` for development, and `npm test -- --watch=false --browsers=ChromeHeadless` for tests. Set `SITE_URL` before `npm run build`; set `API_URL` to select the backend. Run `node scripts/verify-seo-output.mjs` afterward using the same `SITE_URL`.

Run `docker compose up -d --build` separately from `api/` and `web/`; each has its own `.env` and stack.

## Coding Style & Naming Conventions

Write source code identifiers, code comments, documentation comments, and new route segments in English. Keep route segments consistent across locales, preserving locale prefixes and existing public contracts. Use English source copy and the project's localization workflow for player-facing text.

Match nearby code. Use four-space indentation; `web/.editorconfig` specifies single-quoted TypeScript strings. Angular uses kebab-case filenames; C# uses PascalCase types and camelCase parameters. Preserve API layer boundaries and existing dependency-injection patterns. VS Code selects Prettier for web formatting; no npm lint script exists.

Backend use cases follow one operation per class/interface, with a single public `Handler` entry method. Group them by feature and extract shared logic into Application services. See `api/AGENTS.md` for the complete backend conventions and transaction exceptions.

## Mobile-First UI

Mobile usability is a release priority for every new or changed screen, including public pages, gameplay, account settings, administration, dialogs, and error states. Design and implement the narrow phone layout first, then enhance it for tablets and desktops. Keep text legible, touch controls comfortably spaced, and primary actions reachable with the virtual keyboard open. Prevent clipped content, overlapping controls, and page-wide horizontal scrolling. Adapt dense tables and navigation to narrow screens.

Before completing UI work, exercise affected flows at narrow and typical phone widths, then on desktop. Check both themes, supported locales (English only for Admin), and relevant loading, empty, and error states. Include mobile screenshots with validation evidence. Report any unverified cases explicitly.

## Testing Guidelines

Backend tests use xUnit, FakeItEasy, and FluentAssertions in `*Tests.cs`. Web tests use Jasmine/Karma in colocated `*.spec.ts`. Set `VERIFICATION_TEST_CONNECTION` only to a migrated, isolated PostgreSQL database to enable database tests. No coverage threshold is configured. Update all three translations when user-visible strings change, except on administration pages. Administration pages are English-only: do not add language selectors, Angular i18n markers, `$localize` messages or translation catalog entries for their content, dialogs, feedback or pagination.

## Commit & Pull Request Guidelines

Require Conventional Commits with short, imperative descriptions, such as `feat(api): add game export` or `fix(web): handle expired sessions`. Keep each commit scoped to one logical change. Describe affected modules, link relevant issues, report validation results and skipped checks, and include screenshots for UI changes.

## Security & Configuration

Keep credentials in ignored `.env` files or .NET User Secrets. Commit environment examples only. Preserve Compose project names and existing database volumes; avoid destructive resets.

Production deploys published commit tags resolved to digests. Manual dispatch is the default, with automatic deployment enabled only by `DUNGEON_AUTO_DEPLOY=true`. Follow `../infra/docs/VM-SETUP.md` for the shared `deploy` account, `../infra/docs/ADD-PROJECT.md` for per-project VM and GitHub onboarding, and `../infra/apps/dungeon/DEPLOYMENT.md` for Dungeon settings, operation and recovery. Maintain deployment documentation in English. Configure `DUNGEON_SSH_USER=deploy` explicitly and keep each repository's SSH key separate. Keep Dungeon-specific infrastructure scripts under its application directory. Preserve production project `dungeon-production` and volume `dungeon-production_postgres_data`.

Whenever application Compose configuration or environment variables change, update the corresponding production configuration in `../infra/apps/dungeon/` as part of the same work. Keep the production `compose.yaml`, `.env.example`, and `DEPLOYMENT.md` aligned with the application settings, and validate the updated production configuration with `docker compose config --quiet`.

## Emails to users

Always render user-facing emails with the shared EI Dungeon HTML email template. Provide a plain-text alternative with equivalent information and localize both versions in the recipient language supported by the flow. Keep delivery provider code separate from email wording and layout.

## Account identity

Local authentication uses unique normalized email. Identify authorized users and game ownership by the existing internal GUID in application JWT sub. Google identities use a separate provider subject linked to that GUID. FullName/UserName are removed from active contracts and the users table. Google setup and environment configuration are documented in api/docs/google-auth-setup.md. The public GOOGLE_CLIENT_ID is compiled into web builds and mapped to GoogleAuth__ClientId for the API.
