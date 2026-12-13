# Feature Specification — Automatic Character Generation

**ID** `001-geracao-automatica-personagem` · **Date** 2026-12-08 · **Status** Draft
**Source** The feature discussion in this session.

This specification records the design at planning time. Record post-implementation corrections in `../fixes.md`.

## Overview

Let a player prepare an editable character with one click before creating an adventure. Use backend random selection for the name, race, attributes and descriptive inputs. Use the LLM to write the description in the selected game language. Administrators curate the local catalog and can extend it from selected external sources through the existing Administration area.

## User scenarios

### US1 — Generate a playable character (P1)

The player can request a complete character suggestion and adjust it before submitting the adventure form. A ready local catalog is sufficient to exercise the flow.

1. **Given** a draft with a previously selected race and manually entered character values, **when** the player requests generation, **then** all character fields are replaced by a new draw, including the race. The draw may produce the same race by chance.
2. **Given** a Spanish adventure and catalog entries written in multiple languages, **when** the player generates a character, **then** the response includes the chosen name and a description written in Spanish, with a valid race and valid base attributes.
3. **Given** a Free player with two Sparks, **when** they successfully generate a character, edit it and create the adventure, **then** generation consumes one Spark and creation consumes one more. Editing the draft consumes no Spark.
4. **Given** a successful generation whose response was lost, **when** the same player retries that operation, **then** the saved suggestion is recovered and the generation has one debit in total.
5. **Given** a generation request with an unavailable LLM or an unusable model response, **when** no valid suggestion can be delivered, **then** the draft values are preserved and any Spark reservation is released.

### US2 — Manage the local catalog (P2)

An administrator can work with existing `GameInfo` entries without running an import. This story is independently verifiable with seeded or manually created records.

1. **Given** catalog entries across types, **when** the administrator chooses a type and searches for text, **then** the page shows only matching entries, with pagination and an accurate total.
2. **Given** a list with at least six entries, **when** the administrator selects five and confirms deletion, **then** only the five selected records are deleted.
3. **Given** a catalog entry with accented text, **when** the administrator edits its value, **then** the new text is validated and saved with its accents. If it has source attribution, the edit retains that provenance.

### US3 — Import from public sources (P3)

An administrator can preview and import candidates from Skeeto, IPIP and the official D&D SRD. This story is independently verifiable with a blank test catalog and each source's candidate stage.

1. **Given** the Skeeto source with a chosen style and quantity, **when** the administrator requests candidates, **then** the panel displays generated fantasy names available for selection.
2. **Given** a supported IPIP item list or the curated official SRD release, **when** the administrator opens a preview, **then** the candidates appear as personality traits or backgrounds respectively, with source details and editable text before save.
3. **Given** selected candidates containing valid, duplicate and invalid entries, **when** the administrator imports the batch, **then** valid new entries are saved, duplicates and invalid entries are skipped, and the panel reports the disposition of each skipped item.

## Requirements

### Functional requirements

- **FR-001** — Provide a player-facing generation control in the adventure creation form and show the charge before a paid request. Apply the complete result to the draft on success. The player can then edit every field and explicitly submit the existing adventure creation form.
- **FR-002** — Every new generation draws a protagonist race from the existing supported `CharacterRace` enum, regardless of any prior choice, and generates all six base attributes. Each base attribute is an integer from 8 to 18, with a sum of 78, equivalent to distributing 30 points above six base values of 8. Apply racial bonuses through the existing adventure creation rules.
- **FR-003** — Draw the name and narrative inputs from the local catalog independently of the LLM. Feed the model the chosen name, race, attributes and selected narrative inputs as data. Ask it to write a short description in the selected `GameLanguage` and preserve the name in the result. Respect the current form constraints of 4–50 characters for the name and 4–2000 for the description. The name and language fields for the adventure are player inputs.
- **FR-004** — Support English, Brazilian Portuguese and Spanish in the player UI, and use the selected adventure language for prose. Catalog entries may mix languages and retain their original text and accents. Occupation, trait, background, motivation and complication are inputs to the description. They introduce no mechanical class or background field.
- **FR-005** — Charge one Spark for a successful paid generation and one for each successful new roll. Use an operation ID to distinguish a retry from a new roll. Check spendable balance before inference, save a retrievable result with the debit, and release the reservation on failure. Adventure creation remains a separately submitted and charged operation under the existing policy.
- **FR-006** — Provide an Admin-only Character Catalog section with server-side pagination, text search and type filtering. Show the catalog entry values and make source provenance available for imported items. Keep Administration copy in English.
- **FR-007** — Let an administrator edit a single item and delete one or more explicitly selected entries after confirmation. Deleting a batch targets its selected entry IDs, independent of which other records match the filters. Changes apply to future suggestions. Already filled character drafts and saved adventures keep their stored values.
- **FR-008** — Provide a source-driven import workflow with candidate preview, editing, selection and explicit confirmation before writing. Supply names generated from Skeeto's local generator, personality candidates from a supported official IPIP list and short background entries from the curated official SRD 5.2.1. Allow admin management of original local entries for occupations, motivations and complications.
- **FR-009** — Trim surrounding whitespace, ignore blank candidates, validate catalog type and type-appropriate length, and detect duplicates within a batch and against the database. Save the valid new entries and return insertion and skip counts with reasons. Reimporting the same type and value adds no duplicate. Enforce uniqueness under concurrent writes.
- **FR-010** — Preserve source, version or reference, and applicable attribution for imported data. Identify the curated SRD release and supply the CC BY 4.0 attribution required by that release, with adapted text identified as such. Use the source provenance to distinguish IPIP adaptations and generator output from local entries.

### Edge cases

- A click with insufficient spendable balance leaves the draft untouched and reports the balance problem before inference.
- A duplicate or in-flight request cannot commit two suggestions for the same paid operation. A new user-initiated roll uses a different operation ID.
- If a source request fails or returns unusable data, report the source error in Administration and leave the catalog unchanged.
- If the catalog lacks names or other required inputs, report that a suggestion could not be generated and avoid a charge. The initial catalog supplies data for each required category.
- The older `GameInfo` seed includes race values outside the current player enum. Draw races from the player enum. Existing saved games and existing catalog entries can be read after the schema change.

### Key entities

- **Catalog entry** — A `GameInfo` record with ID, type and value, with provenance for imported entries.
- **Character suggestion** — A selected name, localized description, race and six base attribute values. A paid suggestion has an owning user and a recoverable operation result.
- **Import candidate** — A source item or generated value with a proposed catalog type, editable text and source details. Selection and review happen before persistence.

## Success criteria

- **SC-001** — Every successful generation fills all character fields, including a freshly drawn race, and yields attributes eligible for game creation. The adventure name and language retain their chosen values through the generation action.
- **SC-002** — The generated description uses the adventure language for each of the three supported languages, even with mixed-language catalog inputs.
- **SC-003** — One paid generation yields one debit across retries. Zero valid suggestions yield zero confirmed debits.
- **SC-004** — With six or more records, selecting and deleting five removes exactly five. Filtering and pagination reflect the saved catalog.
- **SC-005** — An administrator can import a reviewed batch from each of the three sources through the panel. Reimporting those accepted values adds zero duplicates.

## Out of scope

- Generating or submitting the adventure as part of character generation.
- Public source providers other than Skeeto, IPIP and the official D&D SRD. External source updates are initiated by an administrator.
- Changing game mechanics, race bonuses or the available character fields.
- Live calls to public catalog sources during player generation.

## Rejected alternatives

| Option | Reason |
|---|---|
| Ask the model to invent all fields | A local randomized catalog controls the variety of names and narrative inputs. The model handles prose. |
| Keep the existing race on reroll or roll a race only when the field is empty | The user chose to reroll the entire character on every request. |
| Only seed the catalog manually or provide a paste box for expansion | The user wants source integrations and reviewed batch imports inside Administration. |
| Use the D&D 5e API as the production import source for backgrounds | The checked 2014 route exposes one background. A reviewed official SRD release provides clear provenance and attribution terms. |

## Assumptions

- Apply the existing role policy to generation. CommonUser is charged, while Admin and PremiumUser retain their existing gameplay exemption. The stated one-Spark price applies to each successful paid generation. Creation keeps its own existing price.
- A failed inference delivers an actionable error and preserves the draft. A localized template fallback was discussed as an option. The plan assumes a failed request produces no result and no debit.
- Use the current `GameInfo` model for the catalog and add the narrative categories and provenance it needs. Reuse valid existing names and supply a small reviewed starter dataset for the narrative categories. A generation uses an occupation or background, a trait and at least one motivation or complication.
- Ship the SRD import option as reviewed data from a pinned official release. Fetch supported IPIP lists from the server when the administrator opens their import preview. Run the Skeeto generator locally when its preview is requested. Keep manual single-entry editing and explicit item selection in addition to source import.
- Consider duplicates within the same type after trimming, Unicode canonical normalization and case-insensitive comparison. Preserve accents and the stored spelling. Category-specific size limits follow the character form contract for names and allow short narrative candidates for other types.

## Dependencies

- Existing Angular adventure form, game client, localized strings and Admin shell.
- Existing `GameInfo` persistence and admin import route.
- Existing EF Core/PostgreSQL persistence, Spark reservation service and OpenRouter integration.
- [Skeeto Fantasy Name Generator](https://github.com/skeeto/fantasyname), [official IPIP items](https://ipip.ori.org/newBigFive5broadKey.htm) and [D&D SRD 5.2.1](https://media.dndbeyond.com/compendium-images/srd/5.2/SRD_CC_v5.2.1.pdf).
