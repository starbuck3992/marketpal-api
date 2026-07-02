# MarketPal Engineering Principles (the "constitution")

The decision rules every change to this repo follows. **Both the AI coding agent and the AI reviewer load the relevant docs here**, and humans use them as the source of truth for "how we build things." These are terse MUST / SHOULD / NEVER rules and decision trees — the worked examples and prose live in the module `CLAUDE.md` files and `docs/recipes/`, which these docs link to (never duplicate).

## The docs

| Doc | Read it when… |
|---|---|
| [architecture.md](architecture.md) | Adding a controller/endpoint/handler; anything about layering, CQRS shape, auth, DI wiring |
| [database.md](database.md) | Adding a table/column/migration; choosing a schema; EF config; **canonical decimal precision table** |
| [fmp-integration.md](fmp-integration.md) | Wiring a new **FMP data source** (CSV/JSON, decimals, restatement, pagination) |
| [third-party-integration.md](third-party-integration.md) | Wiring any other external service (email, Discord/Slack, SMS, payments, LLM) — the generic client + outbound-sender pattern |
| [data-parsing.md](data-parsing.md) | Parsing external data and persisting it safely (DateTime kind, decimals, restatement, OOM/batching, idempotency) |
| [shared-utilities.md](shared-utilities.md) | **Before writing any cross-cutting code** — the reuse catalog |
| [testing.md](testing.md) | Writing unit tests (framework, what to test, conventions) |
| [code-review.md](code-review.md) | Reviewing a diff/PR — the reviewer's playbook + checklist |
| [feature-workflow.md](feature-workflow.md) | The end-to-end loop: Asana intake → build → tests → PR → review → FE-doc handoff |
| [asana-setup.md](asana-setup.md) | Setting up the MP Projects board (sections, fields) + the card template the pipeline reads |

## How the pipeline uses these

1. `/feature` (builder) loads [feature-workflow.md](feature-workflow.md) + the docs relevant to the change, implements per the rules.
2. `/tests` follows [testing.md](testing.md).
3. `/review` (reviewer) runs [code-review.md](code-review.md), which treats the other docs as source-of-truth.
4. `/fe-doc` produces the frontend handoff doc.

*(The `/feature`, `/tests`, `/review`, `/fe-doc` skills live under `.claude/skills/`; `/review` uses the `marketpal-reviewer` agent. `/pr` + a CI review bot arrive in Phase 4 once the team adopts GitHub PRs.)*

## Hard rules (repeated in every doc, collected here)

- **Commits**: clean single-line messages — `Feature add - …`, `Refactor - …`, `Docs - …`. **NEVER** a Claude signature or `Co-Authored-By` line.
- **Human gates**: architecture decisions and PR merges are approved by a human. Don't push unless asked (the human pushes).
- **Migrations**: one logical change each; review the generated `.cs`; applied on startup in prod.
- **Build clean**: `dotnet build` must be 0 warnings / 0 errors before a PR.
- **Every API-affecting feature** ships a frontend doc under `docs/frontend/` (template precedent: [dashboard-portfolio-ai.md](../frontend/dashboard-portfolio-ai.md)).

## Keeping this current

When a rule changes, update the principle doc **and** the module `CLAUDE.md` it distills — they must not drift. If you find code that violates a rule here, that's a refactor candidate, not a reason to weaken the rule (see the adherence audit).
