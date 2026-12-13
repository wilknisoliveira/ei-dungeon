# Implementation Plan and Tasks — Automatic Character Generation

**ID** `001-geracao-automatica-personagem` · **Date** 2026-12-08
**Spec** [spec.md](spec.md) · **Standards** `AGENTS.md`, `api/AGENTS.md`, `web/AGENTS.md`

## Technical context

| Area | Existing stack or constraint |
|---|---|
| Backend | ASP.NET Core and .NET 9, EF Core, PostgreSQL, repository interfaces and Unit of Work |
| Model calls | Existing `IGenAi` abstraction and OpenRouter configuration |
| Billing | Free Spark reservations with attempt leases, operation IDs, result receipts and Application-owned transactions |
| Frontend | Angular and Angular Material, reactive forms, locale catalogs for English, Brazilian Portuguese and Spanish |
| Sources | Skeeto generator under the Unlicense, public-domain IPIP items and an attributed CC BY 4.0 SRD release |
| Validation | xUnit, FakeItEasy, FluentAssertions and isolated PostgreSQL for transaction coverage. Jasmine and Karma in ChromeHeadless for the web |

## Approach

1. Extend `GameInfo` for descriptive inputs and imported provenance. Prepare enough reviewed local entries for generation.
2. Draw the name, race, attributes and narrative inputs in a generation use case. Use `IGenAi` solely for the description.
3. Add a Spark operation kind for suggestion generation. Save a user-owned replayable result together with the paid debit using the existing lease flow.
4. Apply the response to the current reactive form and retain manual adventure submission.
5. Expose a filtered catalog and explicit-ID batch operations to Admin users. Add the Administration section using the existing navigation and paginator.
6. Prepare source candidates before administering database writes. Validate, deduplicate and record provenance during import.

## Standards check

| Source | Application |
|---|---|
| `AGENTS.md` | Read affected module guides and applicable repo skills. Coordinate backend and frontend contracts before parallel edits. Validate the integrated behavior and keep all player UI strings localized. |
| `api/AGENTS.md` | One operation per Application use case with a single public `Handler`. Controllers stay thin, enforce role/rate-limit policies and document contracts. Persistence stays behind repository interfaces. |
| `api/README.md`, `api/ARCHITECTURE.md` | Use the current OpenRouter configuration, locale and game-language conventions, existing Free reservation flow and transaction semantics. |
| `web/AGENTS.md`, `web/README.md` | Follow Angular Material patterns. Keep Administration UI, dialogs, feedback and pagination in English. Extend the existing authenticated create-game flow. |
| `api/AGENTS.md`, `web/AGENTS.md` | Validate API and web builds and relevant tests. Use an isolated migrated DB for tests that exercise persistence and concurrency. |

## Files touched

Planned primary paths are listed below. New use-case interfaces and DTOs live in their matching feature folders. EF assigns timestamps to generated migration filenames.

| File | Change |
|---|---|
| `api/ei-back/Core/Domain/Entity/GameInfo.cs` and `api/ei-back/Core/Domain/Enums/InfoType.cs` | Catalog categories, editing and provenance |
| `api/ei-back/Core/Application/Repository/IGameInfoRepository.cs`, `api/ei-back/Infrastructure/Context/Repository/GameInfoRepository.cs` and `api/ei-back/Infrastructure/Context/Map/GameInfoMap.cs` | Sampling, filtered listing, uniqueness and selected-ID writes |
| `api/ei-back/Infrastructure/Context/EIContext.cs` and `api/ei-back/Infrastructure/Migrations/EIContextModelSnapshot.cs` | Mapping for catalog evolution and generation results |
| `api/ei-back/Infrastructure/Utils/GameInfoSeeding.json` | Reviewed starter catalog and clean sample values |
| `api/ei-back/Core/Application/UseCase/Game/GenerateCharacterUseCase.cs`, `api/ei-back/Core/Domain/Enums/SparkOperationKind.cs` and `api/ei-back/UserInterface/Api/GameController.cs` | Generation contract, inference and one-Spark settlement |
| `api/ei-back/UserInterface/Api/GameInfoController.cs` and `api/ei-back/Core/Application/UseCase/GameInfo/Dtos/GameInfoDto.cs` | Admin query, editing, deletion and source import contracts |
| `api/ei-back/Infrastructure/Extensions/ServiceCollectionExtensions.cs` | Dependency registration |
| `web/src/app/pages/home/components/first-steps/first-steps.component.ts`, `web/src/app/pages/home/components/first-steps/first-steps.component.html` and `web/src/app/service/game/game.service.ts` | Player generation control and client |
| `web/src/app/pages/admin/admin.component.ts`, `web/src/app/pages/admin/admin.component.html` and `web/src/app/pages/admin/character-catalog/admin-character-catalog.component.ts` | Administration navigation and catalog management |
| `api/ARCHITECTURE.md`, `api/README.md` and `web/README.md` | Document the new endpoints, transaction, import and UI flows |

## Tasks

### Foundation — Catalog data and conventions

- [X] T001 Read `AGENTS.md`, `api/AGENTS.md`, `api/README.md`, `api/ARCHITECTURE.md`, `web/AGENTS.md` and `web/README.md`. Read local required guidance if present and load the repository skills linked for the affected controllers, contracts, C# code and Angular UI. Confirm the current form limits, role charging, provider abstraction and GameInfo route before changing contracts.
- [X] T002 Extend `api/ei-back/Core/Domain/Enums/InfoType.cs`, `api/ei-back/Core/Domain/Entity/GameInfo.cs` and `api/ei-back/Infrastructure/Context/Map/GameInfoMap.cs` for narrative types and source provenance. Extend `api/ei-back/Core/Application/Repository/IGameInfoRepository.cs` and `api/ei-back/Infrastructure/Context/Repository/GameInfoRepository.cs` for safe sampling by type. Generate the EF migration using `api/ei-back/Infrastructure/Context/EIContext.cs` and inspect `api/ei-back/Infrastructure/Migrations/EIContextModelSnapshot.cs`. Preserve existing enum values and rows. Account for existing exact-value or case-variant data before enforcing normalized uniqueness, with no silent row loss. (depends on T001)
- [X] T003 [P] Update `api/ei-back/Infrastructure/Utils/GameInfoSeeding.json` with reviewed names and starter narrative entries. Review existing names against the form constraints and remove the stray system value from the example. Establish a repeatable initial load when a database starts without usable catalog data, keeping existing entries and making source attribution available wherever sourced content is distributed. Preserve the meaning of intentional administrator deletions when applying future upgrades. (depends on T002)

### US1 — Paid, editable generation (P1)

Successful generation can be exercised against the local starter catalog. The player receives a character that passes adventure validation.

- [X] T004 [US1] Agree on request and result shapes in `api/ei-back/Core/Application/UseCase/Game/Dtos/GenerateCharacterRequest.cs` and `api/ei-back/Core/Application/UseCase/Game/Dtos/GeneratedCharacterDto.cs` before frontend integration. Use the selected game language and an operation ID for paid retries. Return the name, description, race and six base attributes. Document the action in `api/ei-back/UserInterface/Api/GameController.cs` with authenticated role handling, response types and the existing rate-limit convention. (depends on T002)
- [X] T005 [US1] Add `api/ei-back/Core/Application/UseCase/Game/GenerateCharacterUseCase.cs` and `api/ei-back/Core/Application/UseCase/Game/Interfaces/IGenerateCharacterUseCase.cs`. Draw an allowed race each time, distribute exactly 30 points within the base range, draw valid names and narrative inputs, and send those data with the game language to `api/ei-back/Core/Application/Interfaces/IGenAi.cs`. Validate the result before settlement. Use the existing exception mapping for a missing catalog or failed inference. Register the use case in `api/ei-back/Infrastructure/Extensions/ServiceCollectionExtensions.cs`. (depends on T003 and T004)
- [X] T006 [US1] Add `GenerateCharacter` to `api/ei-back/Core/Domain/Enums/SparkOperationKind.cs` and integrate `api/ei-back/Core/Application/Service/Sparks/SparkReservationService.cs` in `api/ei-back/Core/Application/UseCase/Game/GenerateCharacterUseCase.cs`. Persist a replayable suggestion owned by the caller via `api/ei-back/Core/Application/Repository/ICharacterSuggestionRepository.cs`, `api/ei-back/Infrastructure/Context/Repository/CharacterSuggestionRepository.cs` and `api/ei-back/Infrastructure/Context/EIContext.cs`. Save the result and debit atomically under the active lease. Recover a committed result by user and operation. Release unsettled leases on failure. Generate the mapping migration and verify existing Spark operation values continue to deserialize. (depends on T005)
- [X] T007 [P] [US1] Add the agreed client contract to `web/src/app/types/game/generated-character.ts` and `web/src/app/service/game/game.service.ts`. Wire the button, balance update and pending operation handling in `web/src/app/pages/home/components/first-steps/first-steps.component.ts` and `web/src/app/pages/home/components/first-steps/first-steps.component.html`. Display the applicable cost, use the selected game language, reuse the operation ID for uncertain retries, and apply the result as a complete draft update. Add player copy to `web/src/i18n/messages.xlf`, `web/src/i18n/messages.pt-BR.xlf` and `web/src/i18n/messages.es.xlf`. (depends on T004)
- [X] T008 [P] [US1] Cover valid samples, language input, failure outcomes and charge/replay behavior in `api/ei-back.Tests/Core/Application/UseCase/Game/GenerateCharacterUseCaseTests.cs` and `api/ei-back.Tests/Infrastructure/SparkOperationsTests.cs`. Exercise the settled debit and suggestion in an isolated database, including recovery after a lost response. (depends on T006)
- [X] T009 [P] [US1] Cover full replacement with a previously selected race, form editability, separate submission, balance effects and failure handling in `web/src/app/pages/home/components/first-steps/first-steps.component.spec.ts` and `web/src/app/service/game/game.service.spec.ts`. (depends on T007)

### US2 — Admin catalog management (P2)

Verify with a database containing at least six catalog entries, without invoking a source provider.

- [X] T010 [US2] Expand `api/ei-back/UserInterface/Api/GameInfoController.cs` and feature DTOs in `api/ei-back/Core/Application/UseCase/GameInfo/Dtos/GameInfoDto.cs` or adjacent operation-specific files. Add `ListGameInfoUseCase.cs`, `UpdateGameInfoUseCase.cs` and `DeleteGameInfoUseCase.cs` under `api/ei-back/Core/Application/UseCase/GameInfo/`. Implement stable, filtered pagination in `api/ei-back/Infrastructure/Context/Repository/GameInfoRepository.cs`. Validate edits and delete only the supplied IDs in one transaction. All administrative operations require Admin. Keep the existing import entry point compatible with its callers. (depends on T002)
- [X] T011 [US2] Add the section to `web/src/app/pages/admin/admin.component.ts` and `web/src/app/pages/admin/admin.component.html`. Implement the table, filter, search, paging, edit and confirmed selection-based delete in `web/src/app/pages/admin/character-catalog/admin-character-catalog.component.ts` and `web/src/app/pages/admin/character-catalog/admin-character-catalog.component.html`, backed by `web/src/app/service/admin/admin-character-catalog.service.ts`. Show the selected count and give feedback when a write completes. (depends on T010 contract)
- [X] T012 [US2] Verify authorization, filtering, edit validation and deleting exactly five selected records in `api/ei-back.Tests/Infrastructure/GameInfoApiTests.cs` and `web/src/app/pages/admin/character-catalog/admin-character-catalog.component.spec.ts`. (depends on T010 and T011)

### US3 — Reviewed source imports (P3)

Verify the preview and save flow with each source against an isolated empty catalog.

- [X] T013 [US3] Add source adapters under `api/ei-back/Infrastructure/Services/CharacterCatalog/` for local Skeeto name generation, supported official IPIP item lists and reviewed SRD 5.2.1 data. Adapt Skeeto's generator to the existing execution stack and retain its license. Fetch IPIP candidates from server-controlled source URLs. Publish the curated SRD snapshot at `api/ei-back/Infrastructure/Utils/CharacterCatalogSrd.json` with official release attribution and adaptation notes. Keep text in its source language. (depends on T002)
- [X] T014 [US3] Add `api/ei-back/Core/Application/UseCase/GameInfo/PreviewGameInfoImportUseCase.cs` and `api/ei-back/Core/Application/UseCase/GameInfo/ImportGameInfoUseCase.cs`, with Admin-only actions in `api/ei-back/UserInterface/Api/GameInfoController.cs`. Expose preview and commit as separate operations. Validate the final reviewed batch on the server, normalize duplicate keys, handle database conflicts consistently and report disposition per skipped row. Reuse catalog validation where it applies to legacy creation and individual edits. Register dependencies in `api/ei-back/Infrastructure/Extensions/ServiceCollectionExtensions.cs`. (depends on T010 and T013)
- [X] T015 [US3] Add the provider chooser, Skeeto style and quantity inputs, editable candidate preview, row selection and commit summary in `web/src/app/pages/admin/character-catalog/admin-character-catalog.component.ts` and `web/src/app/pages/admin/character-catalog/admin-character-catalog.component.html`. Use `web/src/app/service/admin/admin-character-catalog.service.ts` for both operations. Refresh the displayed catalog after import. (depends on T011 and T014 contract)
- [X] T016 [US3] Extend `api/ei-back.Tests/Infrastructure/GameInfoApiTests.cs` and `web/src/app/pages/admin/character-catalog/admin-character-catalog.component.spec.ts` with source preview, candidate editing, mixed-language values, duplicate reimport, invalid rows and source-failure checks. Use controlled source samples and verify duplicate handling against the database. (depends on T014 and T015)

### Integration, guidelines and validation

- [X] T017 Inspect `AGENTS.md`, `api/AGENTS.md` and `web/AGENTS.md` for statements affected by the final implementation and update affected guidance. Update `api/ARCHITECTURE.md` with generation, Spark persistence and source import behavior, `api/README.md` with catalog setup, and `web/README.md` with the player and Admin workflows. Cross-check documented routes, role policy and commands against the implementation. (depends on US1, US2 and US3)
- [X] T018 Build and test `api/ei-back.Tests/ei-back.Tests.csproj` in Release, run migration and persistence tests against an isolated PostgreSQL database, and run the web build and ChromeHeadless suite using `web/package.json`. Verify all three player locales, balance/retry behavior and Administration batch actions against the acceptance scenarios in `specs/sync/001-geracao-automatica-personagem/agent-artifacts/spec.md`. (depends on T017)

## Execution order

Foundation first. Implement US1, US2 and US3 in priority order. US2 and US3 can each be exercised independently through their Admin workflows. The UI for US3 extends the catalog section created in US2. Parallelize only work with agreed contracts and disjoint files. Verify the integrated result before completion.

## Validation

| Check | Command or action | Expected |
|---|---|---|
| API | `dotnet build api/ei-back.Tests/ei-back.Tests.csproj -c Release` and `dotnet test api/ei-back.Tests/ei-back.Tests.csproj -c Release` | Release build and tests pass |
| Persistence | Apply migrations to an isolated PostgreSQL test database and supply `VERIFICATION_TEST_CONNECTION` for the API tests | Catalog records survive migration. A completed generation and its debit are recoverable. Duplicate imports remain unique. |
| Web | From `web/`, run `npm ci`, `npm test -- --watch=false --browsers=ChromeHeadless`, and the build and SEO verification commands in `web/AGENTS.md` with the same `SITE_URL` | Web tests, build and output verification pass |
| Player journey | Start with a selected race and two Free Sparks, generate, edit and submit | Form receives a complete valid roll. Generation costs one Spark, and creation costs one separately. |
| Administration | Import from each source, filter the saved data, retry a batch and delete five selected entries | Only confirmed new values are imported, source details persist, duplicates are reported and only the selected IDs are removed. |
