---
name: fe-doc
description: Generate the frontend integration doc for a completed feature (every request/response property, all scenarios, gotchas) and hand it back to the originating Asana card. Use when the user types /fe-doc or asks to document a feature for the frontend / for the Asana card / for the FE developer.
---

# /fe-doc — frontend handoff doc

Produce a detailed FE integration doc for the feature on the current branch and hand it to the Asana card, so the FE developer can build against it without reading the backend.

## Step 1 — Gather the FE-visible surface
`git diff development...HEAD` — find every FE-facing change: new/changed endpoints, request models, response DTOs, query params, status codes, enum/code fields, auth requirements. Read the controllers + DTOs involved to get exact shapes and nullability.

## Step 2 — Write the doc
Create `docs/frontend/<feature-slug>.md`. Match the quality bar of the precedent [`docs/frontend/dashboard-portfolio-ai.md`](../../../docs/frontend/dashboard-portfolio-ai.md). Per endpoint, it MUST cover:
- **Method + path + auth** (JWT? who can call it?)
- **Request** — every property: name, type, required/optional, constraints (caps, allowed values, formats), example
- **Response** — every property: name, type, **nullability**, meaning; the literal values of any enum/code field the FE keys on (e.g. `Bullish`/`Bearish`/`Neutral`)
- **All scenarios** — success shapes, empty results, and each error (`400`/`401`/`402`/`404`) with what it means (e.g. `402` → `{ balance, required }`), plus pagination shape
- **Gotchas / surprises** — anything non-obvious: localized fields (en/cs), lazy-fill, "not available yet" nulls, cache behavior, code fields never translated, idempotency, ≤N caps, etc.
Be exhaustive and concrete.

## Step 3 — Hand off to Asana
Post the doc back to the originating card (the one `/feature` used — ask which card if unknown):
- If the Asana MCP exposes a file-attach/upload tool (check via ToolSearch `asana`), attach `docs/frontend/<slug>.md`.
- Otherwise post the full markdown as a comment via `add_comment`, and mention the in-repo path `docs/frontend/<slug>.md`.

## Step 4 — Commit
Commit the doc (`Docs - frontend integration guide for <feature>`). **NEVER** a Claude signature or `Co-Authored-By` line.
