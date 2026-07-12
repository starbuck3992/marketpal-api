---
name: review
description: Review the current branch's diff against the MarketPal engineering constitution (docs/principles/code-review.md) — layering, CQRS, EF/DB pitfalls, security/IDOR, reuse, API contracts, tests. Use when the user types /review or asks for a code review of the work in progress before merge.
---

# /review — constitution-based code review

Reviews the current branch's changes against `docs/principles/`, before the human merges to `development`. This is the "reviewer agent" step of [`docs/principles/feature-workflow.md`](../../../docs/principles/feature-workflow.md).

## How to run it
Launch the **marketpal-reviewer** subagent (Agent tool, `subagent_type: "marketpal-reviewer"`) so the review runs in a fresh, adversarial context. Give it:
- the diff — `git diff development...HEAD` (and `--stat` for the file list)
- the instruction to follow `docs/principles/code-review.md`, treating the sibling principle docs as the source of truth.

(If a subagent isn't available, run the review yourself following `docs/principles/code-review.md`.)

## What the review must do
Per `code-review.md`: **be adversarial** (try to refute each finding), **verify every claim against the code** before reporting, assign **severity** (critical / high / medium / low / nit) with a concrete fix, and dedupe. Cover the checklist dimensions:
- layering / CQRS violations
- EF/DB pitfalls (HasMaxLength/HasPrecision, DateTime kind, AsNoTracking, indexes, migrations, read-then-write races)
- FMP / parsing (NumberStyles.Float, restatement hash, batching + ClearChangeTracker)
- security (every user-scoped query keyed by the JWT user id; unbounded request collections capped; `[Authorize]` present and never a committed commented-out toggle; no secrets/PII in logs)
- reuse (did they reinvent a `shared-utilities.md` helper?)
- API contracts (DTO/nullability changes = FE impact)
- tests present for new behavior

## Output + action
- Present the **confirmed** findings grouped by severity (a clean review with no confirmed issues is a valid, common result — say so plainly; don't invent findings).
- Offer to fix the high/medium ones with the user's OK, then re-build to **0 warnings / 0 errors**.
- Leave the merge to the human.
