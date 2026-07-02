---
name: feature
description: Build a feature end-to-end from an Asana card — pull requirements via the Asana MCP, ask every clarifying question, get architecture approval, then implement on a new branch following docs/principles. Use when the user types /feature <asana-id-or-url> or asks to start/build a feature from an Asana task/card.
---

# /feature — Asana card → built branch

Drives a feature from an Asana card to a built, green branch, following the MarketPal engineering constitution in `docs/principles/`. The human approves the architecture; you do the rest. This is the Intake → Clarify → Build stretch of [`docs/principles/feature-workflow.md`](../../../docs/principles/feature-workflow.md).

**Argument:** an Asana task id or URL. If none was given, ask which card.

## Step 0 — Load the rules
Read `docs/principles/README.md`, then `feature-workflow.md`, then only the docs relevant to this card:
- endpoint / handler / controller → `architecture.md`
- schema / table / column / migration → `database.md`
- new FMP data source → `fmp-integration.md` + `data-parsing.md`
- other external service (email, Discord, SMS, …) → `third-party-integration.md`
- ANY cross-cutting code → `shared-utilities.md` (check the reuse catalog **before** writing plumbing)

## Step 1 — Pull the card (Asana MCP)
The Asana tools are deferred — load them with ToolSearch (`asana`) first. Then `get_task` (or `search_tasks`) by the given id/URL. Parse the card template: **Goal**, **Requirements** (acceptance criteria), **Data sources**, **Constraints / non-goals**, **Open questions**. Also read `get_attachments` and existing comments for context. If the card is thin or off-template, note exactly what's missing.

## Step 2 — Clarify (do NOT skip)
List every ambiguity, undecided detail, and unstated assumption. Ask the user all of them at once (AskUserQuestion). Also post the open questions as a comment on the card (`add_comment`) so the record lives in Asana. Resolve everything before designing.

## Step 3 — Architecture approval gate (HUMAN)
Present a short plan: the approach, the files/layers you'll touch, and every decision the constitution flags — new controller vs extend (`architecture.md` §3), new schema vs existing (`database.md` §2), polymorphic vs FK child (`database.md` §3), reuse vs new shared utility, whether a migration is needed. **Wait for the user's explicit approval. Do not write code before approval.**

## Step 4 — Branch
Start from a freshly-pulled `development` — **always pull the newest remote changes first**, or the branch is based on stale code:
```
git checkout development
git pull                        # fast-forward to origin/development BEFORE branching
git checkout -b feature/<slug>  # slug = kebab-case from the card Goal
```
Never work on `development` directly, and never branch off a `development` you haven't just pulled.

## Step 5 — Build
Implement per the approved plan and the principle docs:
- CQRS shape; result flags/enums, never exceptions for not-found/validation; DTOs not entities (`architecture.md`)
- EF config MUST-DOs; one logical change per migration; review the generated `.cs` (`database.md`)
- reuse the catalog before new plumbing (`shared-utilities.md`)
- user-scoped queries keyed by the JWT user id; cap any unbounded request collection (`code-review.md` security)
- `dotnet build` must be **0 warnings / 0 errors** before you're done.
Commit in logical units with clean single-line messages (`Feature add - …`). **NEVER** a Claude signature or `Co-Authored-By` line.

## Step 6 — Hand off
Report the branch is built and green. Next steps: **`/tests`** → **`/review`** → **`/fe-doc`**, then the human merges to `development` (the team merges locally). If the card touches FE-visible API surface, remind them `/fe-doc` is required for the FE handoff. Do not push unless asked.
