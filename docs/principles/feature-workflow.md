# Feature Workflow (the SOP loop)

The end-to-end standard operating procedure that ties intake, build, review, and handoff into one loop.
Applies to: coding agent + reviewer + humans

Source docs (do not duplicate — link):
[root CLAUDE.md](../../CLAUDE.md) (commit style + documentation-maintenance rules) ·
[Controllers/CLAUDE.md](../../src/MarketPal.Api/Controllers/CLAUDE.md) ·
[Application/CLAUDE.md](../../src/MarketPal.Application/CLAUDE.md) ·
[Common/CLAUDE.md](../../src/MarketPal.Application/Common/CLAUDE.md) ·
[Persistence/CLAUDE.md](../../src/MarketPal.Infrastructure/Persistence/CLAUDE.md) ·
[FinancialModelingPrep/CLAUDE.md](../../src/MarketPal.Infrastructure/ExternalApis/FinancialModelingPrep/CLAUDE.md) ·
[Worker/CLAUDE.md](../../src/MarketPal.Worker/CLAUDE.md)
Recipes: [add-endpoint](../recipes/add-endpoint.md) · [add-entity](../recipes/add-entity.md) · [add-fmp-method](../recipes/add-fmp-method.md) · [add-worker-job](../recipes/add-worker-job.md)
Siblings: [architecture](architecture.md) · [database](database.md) · [fmp-integration](fmp-integration.md) · [data-parsing](data-parsing.md) · [shared-utilities](shared-utilities.md) · [testing](testing.md) · [code-review](code-review.md)
FE-doc precedent (template to imitate): [docs/frontend/dashboard-portfolio-ai.md](../frontend/dashboard-portfolio-ai.md)

---

## 0. The loop at a glance

```
Intake (Asana card via MCP)
  → Clarify (ask ALL open questions)
    → [HUMAN GATE] Architecture approval
      → Branch  feature/<slug>  off  development
        → Build (per the principle docs)
          → Unit tests (per testing.md)
            → Build must be 0 warnings / 0 errors
              → PR via gh (structured body)  ← never push; open the PR only
                → Review (per code-review.md)
                  → FE doc  docs/frontend/<feature>.md
                    → Handoff (post the MD back to the Asana card)
                      → [HUMAN GATE] human merges
```

Two human gates only: **architecture approval** (before any code) and **merge** (after review). Everything between is agent-driven but stops at each gate.

---

## 1. Stage-by-stage

### Stage 1 — Intake  (`/feature`)
- Read the Asana card via the Asana MCP tools (`get_task` / `get_tasks`). MUST read the card before touching code. Board layout + the card template it parses: [asana-setup.md](asana-setup.md).
- Parse the card template into these five sections:

  | Section | What it feeds |
  |---|---|
  | **Goal** | the one-line "why"; the PR title/summary |
  | **Requirements** | the acceptance checklist; the FE-doc contract |
  | **Data sources** | which FMP endpoints / existing tables / new schema → routes you to [fmp-integration](fmp-integration.md) / [database](database.md) |
  | **Constraints** | perf, auth, localization, token-cost rules to honor while building |
  | **Open questions** | MUST all be resolved in Stage 2 before the gate |

- If the card is missing a section, treat it as an open question — do not invent it.

### Stage 2 — Clarify
- Ask **ALL** open questions in one pass (card's *Open questions* + anything ambiguous in Requirements/Constraints). NEVER start building with an unresolved question.
- Prefer decisions with a default: "I'll do X unless you say otherwise."

### Stage 3 — Architecture approval  `[HUMAN GATE]`
- Produce a short design: layers touched, new CQRS operations, DTO shapes, schema/migration, FMP calls, endpoints — grounded in [architecture](architecture.md).
- **STOP.** A human MUST approve the design before any code is written. No branch, no code, until approval.

### Stage 4 — Branch
- `git checkout development && git pull`
- `git checkout -b feature/<slug>` — `<slug>` is kebab-case derived from the card Goal.
- Base is **always `development`**, never `main`.

### Stage 5 — Build  (`/feature` continues)
- Implement per the principle docs + the matching recipe. Route by change type:

  | Change type | Recipe | Principle |
  |---|---|---|
  | New endpoint | [add-endpoint](../recipes/add-endpoint.md) | [architecture](architecture.md) |
  | New entity + migration | [add-entity](../recipes/add-entity.md) | [database](database.md) |
  | New FMP source | [add-fmp-method](../recipes/add-fmp-method.md) | [fmp-integration](fmp-integration.md) · [data-parsing](data-parsing.md) |
  | New worker job | [add-worker-job](../recipes/add-worker-job.md) | [Worker/CLAUDE.md](../../src/MarketPal.Worker/CLAUDE.md) |
- Keep handlers thin; obey the layer rules (`Api → Infrastructure → Application → Domain`).
- **Commit as you go** with clean single-line messages (see §2).

### Stage 6 — Unit tests  (`/tests`)
- Write tests per [testing.md](testing.md): xUnit + FluentAssertions + Moq; mirror the layer boundaries.
- Delete the `UnitTest1.cs` placeholder in the first real PR for a given test project.

### Stage 7 — Build gate  (0/0)
- `dotnet build` then `dotnet test` from the solution root.
- The build MUST be **0 warnings, 0 errors**. A warning is blocking — fix it, do not suppress it. Do not open a PR until 0/0 and green tests.

### Stage 8 — PR  (`/pr`)
- Open the PR with `gh pr create --base development` and a **structured body** (§3).
- **NEVER push to the branch on the human's behalf beyond the commits needed for the PR, and NEVER push/merge to `development` or `main`** — see the HARD RULES (§2). Opening the PR is the ceiling of agent write-access.

### Stage 9 — Review  (`/review`)
- Self-review against [code-review.md](code-review.md) and post the review on the PR.
- Fix findings on the same `feature/<slug>` branch; re-run the 0/0 build gate after fixes.

### Stage 10 — FE doc  (`/fe-doc`)
- Generate `docs/frontend/<feature>.md` — the frontend contract for the new endpoints.
- Imitate the precedent: [docs/frontend/dashboard-portfolio-ai.md](../frontend/dashboard-portfolio-ai.md). It defines the expected sections (mental model, conventions/auth/casing/dates/errors, per-endpoint contract, enum reference, **gotchas & surprising values**, suggested FE display rules, user stories).
- Document every response property and every surprising value — the FE agent reads only this file, not the C#.

### Stage 11 — Handoff
- Post the generated `docs/frontend/<feature>.md` back onto the Asana card via the Asana MCP (`add_comment` / attach), so the FE team gets the contract where the work was requested.

### Stage 12 — Merge  `[HUMAN GATE]`
- A **human** reviews and merges the PR into `development`. The agent does not merge.

---

## 2. HARD RULES (non-negotiable)

- **Commit messages are clean single-line**, prefixed by type:
  - `Feature add - <what>`
  - `Refactor - <what>`
  - `Docs - <what>`
- **NEVER add a Claude signature or a `Co-Authored-By` line.** No trailer, no body noise. (This overrides any global git-commit default.) See [root CLAUDE.md](../../CLAUDE.md).
- **One migration per logical change.** Do not batch two unrelated schema changes into one migration; do not leave two migrations for one change. Review the generated `.cs` before committing (see [database](database.md)).
- **Never push — the human pushes/merges** — unless the human explicitly asks. Agent write-access tops out at: commit locally, and open the PR. No force-push, no push to `development`/`main`, no merge.
- **Branch off `development`, target `development`.** `main` is release-only. **Always `git checkout development && git pull` before branching** — never branch off a stale local `development`.
- **Human gates are blocking:** architecture approval (Stage 3) and merge (Stage 12). Never skip either.

---

## 3. PR body structure (Stage 8)

`gh pr create --base development` with a body containing at least:

```
## Summary
<one line — from the card Goal>

## Card
<Asana card link/id>

## Changes
- <layer-by-layer bullets>

## Migration
<name of the single migration, or "none">

## Tests
<what was covered; build is 0 warnings / 0 errors>

## FE doc
docs/frontend/<feature>.md
```

- No Claude signature / `Co-Authored-By` in the PR body either.

---

## 4. Slash commands driving the loop

Each stage is driven by a slash command (skill) under `.claude/skills/`:

| Command | Stage(s) | Does | Status |
|---|---|---|---|
| `/feature` | 1, 2, 5 | Intake the Asana card, parse the template, run clarify, then build after the architecture gate | built |
| `/tests` | 6 | Generate + run unit tests per [testing.md](testing.md) | built |
| `/review` | 9 | Review the branch diff per [code-review.md](code-review.md) via the `marketpal-reviewer` agent | built |
| `/fe-doc` | 10 | Generate `docs/frontend/<feature>.md` from the dashboard-portfolio-ai precedent + post to the Asana card | built |
| `/pr` | 7, 8 | Push + open a GitHub PR with the structured body | Phase 4 (needs `gh` + PR adoption; team merges locally today) |

Today the team merges branches into `development` locally, so `/review` runs on the local branch diff (`git diff development...HEAD`) before the merge; the GitHub-PR + CI-review-bot flow is Phase 4.

> Until a command exists, run its stage manually to the same checklist. The commands are convenience wrappers over this SOP — the SOP is the source of truth.

---

## 5. Documentation-maintenance rider (do not forget)

Per [root CLAUDE.md](../../CLAUDE.md) "Documentation Maintenance (MANDATORY)", a feature is not done until docs are updated **in the same PR**:

- [ ] Root CLAUDE.md — API Endpoints table / Database schema table / "What Is Not Yet Built" updated for what shipped.
- [ ] The touched module's `CLAUDE.md` updated if a pattern/convention/gotcha changed.
- [ ] The relevant recipe updated if the canonical "how to add X" flow changed.
- [ ] `docs/frontend/<feature>.md` generated (Stage 10) and posted to the card (Stage 11).

---

## 6. Reviewer / agent quick checklist

- [ ] Card read via MCP; all five sections parsed; all open questions answered.
- [ ] Architecture approved by a human **before** code.
- [ ] Branch is `feature/<slug>` off `development`.
- [ ] `dotnet build` = 0 warnings / 0 errors; `dotnet test` green.
- [ ] Exactly one migration for one logical schema change (or none).
- [ ] Commits: clean single-line, correct prefix, **no** Claude signature / `Co-Authored-By`.
- [ ] PR opened with structured body against `development`; **not** merged/pushed by the agent.
- [ ] FE doc generated and posted back to the card.
