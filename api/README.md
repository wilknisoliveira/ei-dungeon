# EI Dungeon API

Backend module for the [EI Dungeon monorepo](../README.md). Read [ARCHITECTURE.md](ARCHITECTURE.md) for application boundaries and [AGENTS.md](AGENTS.md) for contributor rules.

Run the commands in this document from `api/`, unless another directory is specified. Open `api/` as the editor workspace when using its existing `.vscode` launch/tasks configuration.

## Architecture

<img style="width:600px" src="./ei-back/Infrastructure/Utils/EIDungeonArchitecture.png" alt="EI Dungeon Architecture">

See [ARCHITECTURE.md](./ARCHITECTURE.md) for the current application and container architecture.

## Run with Docker Compose

This is the simplest local setup. It runs the backend and PostgreSQL together and requires:

- Docker Engine
- Docker Compose v2 (`docker compose`)

From the `api/` module directory, create your local environment file only if it does not already exist:

```powershell
Copy-Item .env.example .env
```

Edit `.env` before starting the stack. The file is ignored by Git and must not be committed.

| Variable | Purpose | Example default |
|---|---|---|
| `POSTGRES_DB` | PostgreSQL database created for the application | `ei_db` |
| `POSTGRES_USER` | PostgreSQL application user | `ei_dungeon` |
| `POSTGRES_PASSWORD` | Local PostgreSQL password | Development placeholder; change it |
| `POSTGRES_PORT` | PostgreSQL port published on the host | `5432` |
| `BACKEND_PORT` | Backend listen port inside the container and on the host | `8080` |
| `ASPNETCORE_ENVIRONMENT` | ASP.NET Core environment | `Development` |
| `CORS_ALLOWED_ORIGINS` | Comma-separated origins allowed by CORS | `http://localhost:8000` |
| `OPENROUTER_API_KEY` | API key used for generated game responses | Replace the placeholder |
| `JWT_SECRET` | Signing secret for access tokens | Replace the development placeholder |

Compose reads `.env`, builds the PostgreSQL connection string, and maps values to ASP.NET Core environment keys such as `TokenConfigurations__Secret`. These container environment variables override the base values in `appsettings.json`. The `.env` variables are not passed blindly to every container.

Build and start the complete stack:

```powershell
docker compose up -d --build
```

The explicit Compose project name is `ei-dungeon-back`, preserving named database volume `ei-dungeon-back_postgres_data` after relocation. PostgreSQL must pass its health check before the backend starts. On a fresh database volume, PostgreSQL also creates the `uuid-ossp` extension. The backend then applies all pending EF Core migrations during startup.

Check the containers and logs:

```powershell
docker compose ps
docker compose logs -f
```

With the default environment values, open:

- API health: <http://localhost:8080/health>
- Swagger UI in the `Development` environment: <http://localhost:8080/swagger>

If port `8080` or `5432` is already occupied, change `BACKEND_PORT` or `POSTGRES_PORT` in `.env` and start the stack again.

Stop both services without removing their containers or database data:

```powershell
docker compose stop
```

Remove both service containers and their network while preserving database data:

```powershell
docker compose down
```

To reset the local database completely, remove the named volume too:

```powershell
docker compose down -v
```

The `-v` command permanently deletes the local Compose database. PostgreSQL initialization scripts run only when a new data volume is created. If the initialization SQL changes, reset the volume or apply the SQL manually to the existing database.

## Manage only the backend with Docker Compose

Use the service name `backend` to work on the API without stopping or recreating PostgreSQL.

Build only the backend image:

```powershell
docker compose build backend
```

Rebuild and recreate only the backend while PostgreSQL is already running:

```powershell
docker compose up -d --build --no-deps backend
```

The `--no-deps` option prevents Compose from starting or recreating dependencies. Without it, `docker compose up -d backend` may also start the declared `postgres` dependency. Use the complete stack command first when PostgreSQL is not running.

Operate only the backend container:

```powershell
# Stop only the backend
docker compose stop backend

# Start only the existing backend container
docker compose start backend

# Restart only the backend
docker compose restart backend

# Follow only backend logs
docker compose logs -f backend
```

These commands preserve the PostgreSQL container and its named volume. Do not use `docker compose down` when the intention is to affect only the backend because `down` targets the entire Compose project.

## Run without Docker

Install:

- .NET 9 SDK
- PostgreSQL
- `dotnet-ef` if migrations need to be managed locally

Create a PostgreSQL database named `ei_db` and enable the required extension:

```sql
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
```

Keep real configuration in .NET User Secrets or environment variables. The main values are:

- `PostgresConnection:PostgresConnectionString`
- `keys:OpenRouterApiKey`
- `TokenConfigurations:Secret`
- `Cors:AllowedOrigins`

Run migrations from the application project directory:

```powershell
Set-Location .\ei-back
dotnet ef database update --context EIContext
Set-Location ..
```

Start the API:

```powershell
dotnet run --project .\ei-back\ei-back.csproj
```

The default seeded login is `admin@ei-dungeon.invalid` / `admin123`. Change the password after the first login. This administrator is deliberately fictitious: its email is provisioned as verified, but the reserved `.invalid` domain cannot receive verification or password recovery email. The corrective migration updates only the known seeded administrator while it still uses the original Gmail address; customized addresses are preserved. Existing passwords, role, verification timestamp and game ownership are preserved. The initial Character Catalog migration loads starter data. The legacy `POST /api/game/GameInfo` endpoint also accepts manually supplied game information, with `ei-back/Infrastructure/Utils/GameInfoSeeding.json` as a reference.

## Character Catalog

Use **Administration → Character Catalog** to search, edit and delete catalog entries and import reviewed batches. Skeeto name generation runs locally. Paste a JSON array of 1–1,000 objects with `type` and `value` to add entries in bulk. Form generation queries the local catalog and uses the existing OpenRouter configuration to write both the adventure title and the character description in the selected game language.

The local name generator adapts patterns from [Skeeto Fantasy Name Generator](https://github.com/skeeto/fantasyname/tree/e5a475287902457dac09284fb681c13dfdd96715) under the [Unlicense](ei-back/Infrastructure/Services/CharacterCatalog/Skeeto.UNLICENSE).

## Free Sparks

The Sparks worker starts with the API. Configure `SPARKS_OPENROUTER_MANAGEMENT_KEY` with the OpenRouter management key. The inference key continues to use `OPENROUTER_API_KEY`. Sparks reports use the shared administrative recipients described below. The `Sparks` section in [appsettings.json](ei-back/appsettings.json) and [appsettings.Development.json](ei-back/appsettings.Development.json) lists the defaults for direct ASP.NET Core runs. Override them with `Sparks__*` environment variables or .NET User Secrets.

The environment provides initial defaults for cycle capacity, grant amounts, estimated unit cost, closing day and renewal lead. After initialization, use the Admin Sparks page to update those defaults for future cycles. The current-cycle capacity increase is a separate action. The queue interval stays in the environment. See [.env.example](.env.example) for the starter values.

Renewal and reporting use `America/Sao_Paulo`. Rollover requires provider credits for the full new cycle capacity plus outstanding commitments from earlier cycles. A failed check pauses new grants until a successful automatic check. A confirmed deficit requires a manual reset, which checks coverage against the current control line rounded up to whole Sparks, plus commitments from earlier cycles. Previously issued grants retain their original expiration.

## Support tickets and operational email

Players open and follow private tickets from Guild Mail. Administrators use **Support tickets** to filter the queue, reply, and update status. Players can optionally rate a closed conversation.

For local Compose, set `NOTIFICATIONS_ADMINISTRATIVE_RECIPIENTS` to the comma-separated list that receives Sparks reports and ticket alerts. Direct API hosts can set `Notifications__AdministrativeRecipientsCsv` or use .NET User Secrets. The existing production Compose mapping for `SPARKS_ADMINISTRATIVE_RECIPIENTS` still works through the legacy `Sparks:AdministrativeRecipientsCsv` fallback. The canonical value takes precedence when both are populated.

Player emails use the existing Resend configuration and the shared EI Dungeon email layout. A notice identifies the response or status change and includes the conversation link and update time. It uses the interface language captured from `Accept-Language` when the player opened the conversation. The Sparks waitlist grant notice uses the same layout and the language captured when the player joined the queue.

Set `NOTIFICATIONS_WEB_ORIGIN` in local Compose or `Notifications__WebOrigin` on direct hosts to override the first valid web origin from `Cors:AllowedOrigins`. Use the public frontend origin for deployments. Delivery is attempted after the ticket change is saved. A delivery failure is logged and the conversation remains available in the app.

## Tests

```powershell
dotnet build .\ei-back\ei-back.csproj
dotnet test .\ei-back.Tests\ei-back.Tests.csproj
```

Database-backed tests are enabled by `VERIFICATION_TEST_CONNECTION`. Point it only at an isolated PostgreSQL database with the application migrations and `uuid-ossp` applied; without it, those tests are skipped. Ordinary tests do not require an AI key or email delivery.

## Container image pipeline

The [GitHub Actions workflow](../.github/workflows/api-container.yml) builds the application, runs unit tests, and builds the Linux AMD64 Docker image on pull requests targeting `main` and pushes to `main`. Commands run from `api/`, which is also the Docker build context. A failed build or test prevents the container job from running. The copied workflow under `api/.github/` is an inactive reference; the root workflow is authoritative.

Only pushes to `main` publish to GitHub Container Registry:

- `ghcr.io/wilknisoliveira/ei-dungeon/api:latest`
- `ghcr.io/wilknisoliveira/ei-dungeon/api:sha-<full-commit-sha>`

Use the commit tag to select a specific build. The workflow derives the image path from the repository name and uses the built-in `GITHUB_TOKEN` with package write permission. GitHub Actions and package publishing must be allowed by repository or organization policies. Configure pull access in GitHub package settings, then point `BACKEND_IMAGE` at a published tag or digest when deploying.

Pull requests never log in to the registry or publish images. Database credentials, the JWT secret, and AI API keys are only needed when running the application. After successful main publication, an optional deployment job calls the shared SSH workflow when repository variable `DUNGEON_AUTO_DEPLOY=true`.

Manual production deployment uses **Actions → Deploy production → Run workflow**, service `backend` and its published commit tag. The workflow verifies main publication, pins the registry digest and runs the provisioned script in `/opt/infra/apps/dungeon/scripts/deploy.sh`. The script backs up the database before replacement and checks local/public `/health`. Production setup and recovery are documented in the sibling `../../infra/apps/dungeon/DEPLOYMENT.md`. The `production` environment can require a reviewer when supported by the GitHub plan. Runtime Resend and verification-key configuration must also be checked through the authentication journeys because `/health` only checks database connectivity.

To require these checks before merging, configure a branch protection rule or ruleset for `main` requiring `API build and test` and `API container (publish on main)`. The `API container` workflow uses its own concurrency group and Docker cache scope, separate from the web image. No remote ruleset changes or image publication are performed by the local migration.


## Verification and recovery email (Resend)

The backend sends email verification and password recovery codes through the Resend SDK. Configure these backend-only settings with User Secrets or environment variables:

| Setting | Environment variable | Value |
|---|---|---|
| `Resend:ApiToken` | `Resend__ApiToken` | Resend API key with permission to send emails |
| `Resend:From` | `Resend__From` | Sender allowed by your Resend account, e.g. `EI Dungeon <noreply@your-domain.com>` |
| `VerificationCode:HashKey` | `VerificationCode__HashKey` | Independent stable random secret for code protection, at least 32 UTF-8 bytes |

For local Docker Compose, populate `RESEND_API_TOKEN`, `RESEND_FROM` and `VERIFICATION_CODE_HASH_KEY` in the Git-ignored `.env`; Compose maps them to the settings above. Direct `dotnet run` reads User Secrets in Development. The placeholders in appsettings.json do not contain working credentials.

```powershell
dotnet user-secrets set "Resend:ApiToken" "YOUR_RESEND_API_KEY" --project .\ei-back\ei-back.csproj
dotnet user-secrets set "Resend:From" "EI Dungeon <noreply@your-domain.com>" --project .\ei-back\ei-back.csproj
```

The sender/domain must be allowed by Resend; see [Resend's .NET setup](https://resend.com/docs/send-with-dotnet). API acceptance does not guarantee inbox delivery. Messages are localized using the request culture (frontend header Accept-Language: en, pt-BR or es), defaulting to English; the expiration wording comes from the issued code lifetime. Delivery failures do not undo registration or expose account existence through request responses. No automatic resend worker or delivery webhook is included.

## Google authentication and account identity

Local registration and sign-in use email. FullName and UserName are removed from active contracts and storage. JWT subjects and authorized game operations use the existing internal user GUID. The external Google subject is associated with that GUID. New Google users with authoritative verified email can finish registration from the login or signup page by confirming the Terms in the application dialog. New email and Google accounts submit the active Terms version during signup. The API records the version and UTC acceptance time on the user when it creates the account. Existing users can sign in without an acceptance record. Existing email requires explicit same-email linking from authenticated Settings. Other new addresses use traditional registration and email confirmation.

Configure the public web client ID with GoogleAuth:ClientId in User Secrets or GoogleAuth__ClientId at runtime. Local Compose maps GOOGLE_CLIENT_ID from its environment. A missing value disables Google operations and preserves local credential access. Frontend and API must agree on the Client ID. See the [Google setup tutorial](docs/google-auth-setup.md) and [frontend integration conventions](../web/README.md#google-sign-in-and-simpler-registration). HTTP contracts are defined by controller actions, DTOs and Swagger.

Password recovery applies only to verified accounts that already have a local password. Google-only users create their first password in authenticated Settings with a fresh linked-Google proof. New Google operations own their UnitOfWork transaction and do not receive a second controller commit.

The SimplifyUserIdentityAndAddGoogleAuth migration drops the two profile columns and supports password-less local credential state. Back up before rollout and coordinate API/web versions. Old API images cannot query the new schema. The migration refuses schema-only rollback because removed usernames/full names cannot be reconstructed. Follow the Dungeon production runbook for backup-based recovery.

## Browser session and Remember me

`POST /api/user/auth/signin` and `POST /api/user/auth/google` accept the optional `rememberMe` flag. Browser clients send credentials and a trusted `Origin`. The response contains an access JWT for Bearer requests and sets the HttpOnly refresh cookie. The unchecked mode uses a session cookie. The checked mode allows restoration across browser restarts within a rolling seven-day inactivity window and a 30-day maximum from sign-in.

Call `POST /api/user/auth/refresh` and `POST /api/user/auth/logout` with the cookie and trusted origin. Both endpoints accept an empty body and work without an access JWT. Refresh issues a new access JWT and rotates the cookie. A concurrent refresh can return 409 while the browser receives the new cookie from the successful request. Logout revokes the current session and returns 204 after clearing the cookie.

Coordinate the frontend/API release and plan for users to sign in again. Keep the two origins same-site, use HTTPS in production and include the exact frontend origin in `Cors:AllowedOrigins`. The [architecture guide](ARCHITECTURE.md#browser-session-and-refresh) describes revocation and persistence.

## Premium subscriptions

Premium uses hosted Stripe Checkout and Customer Portal. The API matches Stripe customers to the internal account ID. Signed Stripe events authorize paid periods and their 750-Spark allowances. Existing Free grants keep their original expiry, and Free capacity remains independent of paid grants.

### Sandbox setup

1. In the WildForges sandbox, configure a single product with recurring monthly card prices for BRL 39.90 and USD 7.99. Keep Adaptive Pricing and other payment methods disabled for this offer. Supply the two Price IDs.
2. Configure the secret API key and webhook signing secret as `Stripe:SecretKey` and `Stripe:WebhookSecret` in User Secrets, or set the corresponding `STRIPE_*` variables in Compose. Keep the site origin in `Stripe:SiteUrl` (`STRIPE_SITE_URL` in Compose). Match the public HTTPS origin in production.
3. Configure the endpoint `/api/subscription/webhook` for Stripe API version `2026-11-18.endive`. Subscribe to Checkout completion and expiry, invoice payment and failure, subscription update, pause, resume and deletion, and charge refund and dispute events. Check the handler's event list when configuring the destination.
4. In Customer Portal, allow card management, invoices, cancellation at period end and reversal. Configure Smart Retries for up to eight additional attempts over 14 days with cancellation on exhaustion. Verify automatic pause on renewal failure with flexible billing. In the recovery settings enable automatic resumption and reset the billing cycle anchor to the resumption date. Exercise the original invoice and the offsetting resumption invoice in the sandbox to verify the new period and one effective monthly charge.
5. Enable Stripe receipts for successful payments and refunds. Disable upcoming renewal and expiring card notices and avoid duplicate failure notices. Verify the requested descriptor `WILDFORGES EI DUNGEON` and actual account card eligibility.
6. Configure `IPinfo:Token` (`IPINFO_TOKEN` in Compose) for backend country lookup. Populate the trusted Nginx proxy address so the API uses the forwarded player address. Region estimates use [IPinfo Lite](https://ipinfo.io/lite). Unknown regions or unavailable lookup fall back to USD.

### Launch and operations

Account deletion immediately expires the customer’s open Checkout sessions and cancels subscriptions before deleting the player account. A Stripe failure leaves the account available for a retry. Retrying skips subscriptions and sessions Stripe has already closed. Refunds remain subject to the Guild Mail review process.

- Confirm recurring USD is supported for the WildForges Brazilian account. Confirm credit-only support and descriptor approval, the effective fees in both currencies, and monitor thresholds without collecting tax until tax obligations have been reviewed. Confirm the business address and product tax category. Review Brazilian and international tax and consumer requirements before enabling live Checkout.
- Review refund requests in Guild Mail and execute approved refunds in Stripe Dashboard. Recheck the relevant grant's consumption and reservations, confirm the payment identity, and check for open disputes before issuing a refund. First purchases qualify in the first seven calendar days regardless of Sparks consumed. Renewal and later-purchase refunds under the standard policy require zero paid-lot consumption. Review exceptions individually.
- Monitor Premium Sparks from the separate Admin section. The queue cadence is also the automatic provider refresh cadence. Manual coverage checks refresh the estimate without running queue distribution. Investigate stale readings and top up OpenRouter when coverage alerts indicate a shortfall.
