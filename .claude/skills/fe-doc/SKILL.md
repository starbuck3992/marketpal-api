---
name: fe-doc
description: Generate the frontend integration doc for a completed feature (every request/response property, all scenarios, gotchas) and hand it back to the originating Asana card. Use when the user types /fe-doc or asks to document a feature for the frontend / for the Asana card / for the FE developer.
---

# /fe-doc — frontend handoff doc

Produce a detailed FE integration doc for the feature on the current branch and hand it to the Asana card, so the FE developer can build against it without reading the backend.

## Step 1 — Gather the FE-visible surface
`git diff development...HEAD` — find every FE-facing change: new/changed endpoints, request models, response DTOs, query params, status codes, enum/code fields, auth requirements. Read the controllers + DTOs involved to get exact shapes and nullability.

## Step 2 — Write the doc
Create `docs/frontend/<feature-slug>.md`. Match the quality bar of the precedent [`docs/frontend/dashboard-portfolio-ai.md`](../../../docs/frontend/dashboard-portfolio-ai.md).

**Lead with action, not context.** The doc MUST open with a `## What the FE needs to do` section, before any endpoint tables or feature background. It states the **sole facts of what the FE must build**, split into three buckets:
- **Required** — the concrete changes the FE *must* make (e.g. "render the new `positioningNote` field; hide when null"). Be specific: which field/endpoint, what to render, what the null/empty case looks like. If the FE does nothing, what breaks?
- **No action needed** — what works automatically and why (localized strings auto-render, unchanged endpoints, backward-compatible additive fields). This reassures the FE dev they can skip large parts.
- **Optional** — nice-to-haves (e.g. localizing an English code field's label).

Keep this section tight — it's a checklist, not prose. Everything after it is reference detail. Then, per endpoint, the reference section MUST cover:
- **Method + path + auth** (JWT? who can call it?)
- **Request** — every property: name, type, required/optional, constraints (caps, allowed values, formats), example
- **Response** — every property: name, type, **nullability**, meaning; the literal values of any enum/code field the FE keys on (e.g. `Bullish`/`Bearish`/`Neutral`)
- **All scenarios** — success shapes, empty results, and each error (`400`/`401`/`402`/`404`) with what it means (e.g. `402` → `{ balance, required }`), plus pagination shape
- **Gotchas / surprises** — anything non-obvious: localized fields (en/cs), lazy-fill, "not available yet" nulls, cache behavior, code fields never translated, idempotency, ≤N caps, etc.
Be exhaustive and concrete.

## Step 3 — Hand off to Asana
Move the originating card (the one `/feature` used — ask which card if unknown) to the **FE Handoff** section, and post a comment with the handoff:
- Move: `update_tasks` with `add_projects: [{project_id, section_id}]` where `section_id` is the "FE Handoff" section of the BE Features board (see `docs/principles/asana-setup.md` for GIDs).
- Comment: post the **`What the FE needs to do` checklist** (Required / No action needed / Optional) — the sole facts, not the whole doc. End with a pointer to the full in-repo reference: `docs/frontend/<slug>.md`.
- If the Asana MCP exposes a file-attach/upload tool (check via ToolSearch `asana`), also attach `docs/frontend/<slug>.md`; otherwise the in-repo path is the reference.

## Step 4 — Commit
Commit the doc (`Docs - frontend integration guide for <feature>`). **NEVER** a Claude signature or `Co-Authored-By` line.
