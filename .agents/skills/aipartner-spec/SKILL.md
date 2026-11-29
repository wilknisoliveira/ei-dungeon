---
name: "aipartner-spec"
description: "Turn the discussion into a plan: one readable document for you, and the detailed artifacts the implementation agent needs."
argument-hint: "Optional: which feature, what to adjust, or whether to sync"
user-invocable: true
disable-model-invocation: true
---

## User Input

```text
$ARGUMENTS
```

Empty means "spec the feature we just discussed". Otherwise it names a feature or describes an
adjustment to an existing plan.

## What this command produces

```text
specs/local/NNN-slug/
├── plan.md                      ← for the user. The only document meant to be read.
└── agent-artifacts/
    ├── spec.md                  ← for agents. What gets built and why.
    └── tasks.md                 ← for agents. How it gets built, as executable tasks.
```

Three files. Not seven.

## Hard rules

- **Never run a git write command.** No branch, no commit, no checkout. You create
  directories and files under `specs/`. You may also edit the root `.gitignore` to
  protect local specs as described below.
- **Do not implement anything.** This command writes documents. Implementation is
  `/aipartner-execute`.
- **Do not invent.** Nothing enters these files that was not agreed in the talk or detected
  in the codebase. Anything you inferred goes in an explicit **Assumptions** section.
- **No unresolved markers.** Do not leave `[NEEDS CLARIFICATION]` or an empty placeholder
  behind. If something is genuinely undecided and matters, ask — at most three questions,
  each with options and a recommendation.

## Language

- `agent-artifacts/spec.md` and `agent-artifacts/tasks.md`: **always English.**
- `plan.md` and everything you say in chat: **the user's language.**

## Templates

Template paths in this file — `templates/spec-template.md`, `templates/tasks-template.md`, `templates/plan-template.md` — are relative to **this
skill's own directory**, not to the project root. Resolve them there.

## Steps

### 1. Load context

Read root `AGENTS.md` and `CLAUDE.md` when present, their Required reading, applicable
directory instructions, and the project guidelines and code relevant to the discussion.
Already-read files count unless changed. Root `CLAUDE.md` is the standards location when it
exists; otherwise use root `AGENTS.md`. Read both when both exist.

If existing project rules or documentation practices conflict with aipartner guidance,
explain the specific conflict and ask how to resolve it before writing affected artifacts.
Respect existing architecture and documentation conventions instead of silently replacing
them. Do not create a separate standards or session-memory file.

Use the discussion in session context as the source of decisions. If neither that context
nor a sufficient explicit request is available, offer `/aipartner-talk` first. If the user
wants to proceed anyway, distinguish their requirements from your labelled assumptions.
Missing root standards do not block planning: use available guidance and code, and suggest
`/aipartner-initial` when useful.

### 2. Resolve the feature folder

**New feature**: default to `specs/local/NNN-slug/` for immediate work. Use
`specs/sync/NNN-slug/` when the user asks to sync or save the spec for later. Take the
highest numeric prefix among feature folders directly under `specs/local/`, `specs/sync/`,
and legacy `specs/`, add one, and pad to at least three digits. Start at `001` when no
prefix exists. Derive a short kebab-case slug from the agreed feature name.

**Updating an existing feature**: resolve the exact path or feature from the request or
established context across those three locations. Ask if several features could match.
Reuse its folder by default. If the user asks to sync a local spec, move the entire folder
to `specs/sync/`, keeping its name and all contents, including any fix log. Verify that
the destination is available and can be tracked before moving. If it already exists,
ask how to resolve the collision before changing either folder. Report the new path.

**Check Git visibility before writing or moving**: use read-only Git commands to check
the proposed plan, artifact, and fix-log paths. For local specs, ensure they are ignored
and no files in the selected folder are already tracked. If needed, add `/specs/local/`
to the root `.gitignore`, preserving other rules and avoiding duplicates, then recheck.
For synced specs, ensure the incoming files and standard artifacts can be tracked.
If project rules still conflict or local files are already tracked, explain the conflict
and ask before proceeding. Never force-add or untrack files.

### 3. Write `agent-artifacts/spec.md`

From `templates/spec-template.md`.

This file is read only by agents, so be precise and complete — detail is welcome. But detail
is not licence to invent. Every requirement traces back to something the user said or
something the code shows.

- User stories prioritised P1, P2, P3, each **independently testable** — implement only that
  story and something useful works.
- Acceptance scenarios in `**Given** … **When** … **Then** …` form.
- Requirements as `FR-001`, each testable. If you cannot imagine the test, rewrite it.
- Success criteria as `SC-001`, measurable and technology-agnostic — outcomes, not response
  times.
- **Out of Scope** — what the talk ruled out. This is binding during execution.
- **Rejected alternatives** — the options considered and the reason each lost. This is the only
  place the reasoning survives once the session ends; without it a future session re-argues a
  decision that was already made.
- **Assumptions** — everything you filled in that the user did not confirm. An unlisted
  assumption is a silent invention.

### 4. Write `agent-artifacts/tasks.md`

From `templates/tasks-template.md`. This merges what spec-kit split across
`plan.md` and `tasks.md`.

- **Technical Context** — the stack, from project standards plus whatever this feature adds.
- **Approach** — how it gets built in 5-10 lines, so the task list reads as obvious rather
  than arbitrary.
- **Standards Check** — how the feature complies with the selected root instruction file
  and relevant project guidelines. Record actual source paths.
  Anything that breaks a documented standard goes in the deviations table with a
  justification and the user's resolution of any conflict. A justification alone does not
  override project guidance; unresolved conflicts block affected planning.
- **Files Touched** — exact paths, including affected project guidelines.
- **Tasks** — `- [ ] T001 [P] [US1] Description with exact file path`. Phased: Setup →
  Foundational → one phase per user story in priority order → Polish. Drop any phase with
  nothing in it; most existing projects need no Setup phase.
- Include test tasks only when the project standards require tests for this kind of change,
  or the user asked. Do not add a test phase by reflex.

Include tasks to inspect and update every affected project guideline (README, architecture,
root instruction files, and other relevant documents), and validate those updates.

Each task must be executable by an agent holding no other context.

### 5. Write `plan.md`

From `templates/plan-template.md`, in the user's language.

This is the only document the user reads. It must fit on roughly one screen.

| Section | Content |
|---|---|
| Summary | ≤10 lines — what gets built, why, and the decision that shapes everything else |
| What changes | table: area · change · impact |
| Scope | table: in / out |
| Work overview | table: phase · what · files touched · depends on |
| Risks and assumptions | table |
| How to validate | the commands to run and what to look at |

Summarise the agent artifacts. Do not restate them. If `plan.md` is getting long, you are
duplicating.

### 6. Report

Your reply is:

1. The **Summary** section, as written in `plan.md`
2. The assumptions and decisions the user genuinely needs to know about — the ones where you
   chose something they did not explicitly confirm
3. The paths, in one line
4. Next step: `/aipartner-execute`, or `/aipartner-talk` if something is still open

Nothing else. Do not paste the plan, do not list every task, do not summarise your own
summary.

## Adjustments and re-runs

The user can ask for changes right after this command, or run it again later after more
`/aipartner-talk`.

Either way: update the files in the resolved feature folder, and append a
dated line to the **Changelog** table in `plan.md` saying what changed. Never create a new
feature folder just to revise a spec.

When the change contradicts something already agreed, say so before rewriting it.
