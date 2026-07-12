# Code Review Playbook

The reviewer's operating manual — how to review MarketPal changes and exactly what to look for.
Applies to: coding agent + reviewer + humans

> This drives the `/review` command and the reviewer agent. It is the checklist; the **sibling principle docs are the source of truth** for each rule's rationale and the deep examples. When you flag something, cite the sibling doc + the real file, don't re-explain it here.
>
> Source docs (do not duplicate — link):
> [root CLAUDE.md](../../CLAUDE.md) ·
> [Controllers/CLAUDE.md](../../src/MarketPal.Api/Controllers/CLAUDE.md) ·
> [Application/CLAUDE.md](../../src/MarketPal.Application/CLAUDE.md) ·
> [Common/CLAUDE.md](../../src/MarketPal.Application/Common/CLAUDE.md) ·
> [Persistence/CLAUDE.md](../../src/MarketPal.Infrastructure/Persistence/CLAUDE.md) ·
> [FMP/CLAUDE.md](../../src/MarketPal.Infrastructure/ExternalApis/FinancialModelingPrep/CLAUDE.md) ·
> [Worker/CLAUDE.md](../../src/MarketPal.Worker/CLAUDE.md)
>
> Siblings: [architecture](architecture.md) · [database](database.md) · [fmp-integration](fmp-integration.md) · [data-parsing](data-parsing.md) · [shared-utilities](shared-utilities.md) · [testing](testing.md) · [feature-workflow](feature-workflow.md)

---

## 1. How to review — the discipline

The review is only as good as its signal-to-noise. A false positive costs more than a missed nit, because it trains everyone to ignore you. Follow this loop for **every** finding.

### The adversarial loop (MUST)

1. **Form the hypothesis** — "this is a bug / a violation."
2. **Try to REFUTE it.** Actively look for the reason it's actually fine: a guard earlier in the method, a cap in the handler, a `[Authorize]` on the class, a `HasPrecision` in the entity config, an existing shared utility that already handles it. Open the file and read it — do not reason from the diff alone.
3. **Confirm against the code.** `grep`/read the real definition. Cite the exact `path:line` and the real type/method name. If you cannot point at the line, you do not have a finding.
4. **Only then report.** If step 2 refuted it, drop it silently.

### Hard rules

- NEVER report an unverified claim. "This might…" / "consider whether…" without a confirmed line is noise — cut it.
- NEVER invent an API, method, or convention. If you assert "use `XyzHelper`", it MUST exist in the repo (grep it first). See [shared-utilities.md](shared-utilities.md) for the real catalog.
- **Dedupe.** One finding per root cause, even if it recurs in five files — list the occurrences under one item, don't file five.
- **Scope to the diff.** Review what changed and what the change breaks. Don't rewrite unrelated code. Pre-existing issues in untouched code → mention at most once as "pre-existing, out of scope."
- Acknowledge nothing you didn't check. No blanket "tests look good" if you didn't read them.

### Severity (assign one per finding)

| Severity | Meaning | Examples |
|---|---|---|
| **critical** | Data loss, security hole, or prod outage if merged | IDOR (user reads another user's data); secret/PII in logs; migration that drops a column with live data; unbounded FMP/DB load that OOMs Cloud Run |
| **high** | Wrong results or a broken contract, but recoverable | `CreatedAt` clobbered on restatement update; DTO field removed → FE breaks; missing `AsNoTracking` on a hot bulk read; N+1 on a paged endpoint |
| **medium** | Works now, will bite later | Missing `HasPrecision`/`HasMaxLength`; validation in the wrong layer; missing composite index |
| **low** | Minor correctness/clarity | Nullable dishonesty; inconsistent naming vs the conventions |
| **nit** | Style/preference | Formatting, wording. Prefix `nit:`. Never block on these. |

Report critical/high first. If a change is clean, say so plainly — do not manufacture findings to look thorough.

---

## 2. MarketPal checklist — by dimension

Each item is a thing to verify. The **decision** is what to do when it's violated. Cite the linked doc as the source of truth.

### 2.1 Architecture & layering → [architecture.md](architecture.md)

Dependency direction is one-way: `Api → Infrastructure → Application → Domain`.

- [ ] **EF Core / HttpClient leaking into Application.** Run `grep -rn "EntityFrameworkCore\|System.Net.Http\|HttpClient\|DbContext" src/MarketPal.Application/` — **any** hit is a violation. → **critical/high.**
- [ ] **Domain gained a dependency.** `MarketPal.Domain` references any project or NuGet package → violation. Entities stay plain, inherit `BaseEntity`. → **high.**
- [ ] **Controller has logic or bypasses MediatR.** A controller MUST inject only `ISender` and dispatch via `sender.Send(...)`. If it news up a repo, touches `DbContext`, or calls `FmpClient` → violation. → **high.**
- [ ] **Handler is fat.** Heavy logic in a handler that belongs in a `Common/` helper (YoY, filtering, hashing, classification) — see [shared-utilities.md](shared-utilities.md). → **medium.**
- [ ] **Primary-constructor injection** used on handlers (`public class FooHandler(IDep dep) : IRequestHandler<...>`). Field-injection or a manual ctor → **nit/low.**

### 2.2 CQRS conventions → [architecture.md](architecture.md) · [Application/CLAUDE.md](../../src/MarketPal.Application/CLAUDE.md)

- [ ] **Exceptions used for control flow.** `throw new KeyNotFoundException`/`ArgumentException` for "not found" or "invalid input" → violation. Use a **result-record flag** (`bool StockFound`, `bool ValidPeriod`) or an `enum` outcome; the controller maps it to the HTTP code. Exceptions are reserved for "this should never happen." → **high.**
- [ ] **>2 outcomes returned as loose bools.** Success/invalid/conflict must be an `enum` outcome so the controller `switch` is exhaustive (see `CreateWatchlistOutcome`). → **medium.**
- [ ] **Domain entity returned from a handler/endpoint.** Handlers map entity → DTO inside `.Select(...)`; DTOs are `record`s in `{Feature}/Dtos/` or `Common/Models/`. Never expose `Stock`, `BalanceSheet`, etc. directly. → **high.**
- [ ] **Result record split from its request record.** They live in the **same file**. → **nit.**
- [ ] **New `FmpClient` method not on `IFmpClient`.** Application only sees the interface — a method absent from `IFmpClient` is unreachable. → **high.** See [fmp-integration.md](fmp-integration.md).

### 2.3 EF Core / database → [database.md](database.md) · [Persistence/CLAUDE.md](../../src/MarketPal.Infrastructure/Persistence/CLAUDE.md)

- [ ] **Decimal without `HasPrecision`.** Every `decimal` property in an entity config MUST set `HasPrecision`, matching the `Clamp(...)` scale in `FmpClient.cs`. Missing → Postgres defaults to `numeric(18,2)`, silently rounding/overflowing. → **medium/high** (high if it truncates money).
- [ ] **String without `HasMaxLength`.** Every string property → `HasMaxLength`. → **medium.**
- [ ] **`ToTable("table", "schema")` missing.** Schema is set per entity config, never inferred. → **medium.**
- [ ] **`DateTime.Kind` bug.** An FMP-parsed `DateTime` (`Kind=Unspecified`) stored on an entity or put into a `HashSet`/`Dictionary` dedup key **without** `DateTime.SpecifyKind(d, DateTimeKind.Utc)` → silent mismatch vs Postgres `timestamptz` (`Kind=Utc`). `DateOnly` fields are exempt. → **high.** See [data-parsing.md](data-parsing.md) §1.
- [ ] **Missing `AsNoTracking` on a read.** Read-only queries and existence/projection reads MUST be `.AsNoTracking()`. On bulk paths, omission accumulates the change-tracker and OOMs. → **high** on bulk, **medium** on single-row.
- [ ] **N+1.** A loop issuing one query per item on a paged/list endpoint. Prefer a projected batch read (`GetTickerIdMapAsync`, `GetExistingKeysAsync`). → **high.**
- [ ] **Missing / wrong index.** New natural key → composite unique index via `HasIndex(...).IsUnique()`. Leading column must be the most selective. Cross-listed data (GOOGL/GOOG insider trades) MUST include `StockId` in the key or classes collide on the same SEC filing. → **medium/high.**
- [ ] **Migration correctness.** One migration per logical change; PascalCase "verb + thing" name; the generated `.cs` reviewed (EF sometimes emits column reorders / default rewrites); NEVER edit a migration already applied to prod — add a new one. → **high** for edits to applied migrations.
- [ ] **Data backfill missing.** A new NOT-NULL column on a populated table needs a DB default or a backfill step (e.g. `Language` NOT NULL default `"cs"`, existing rows backfilled). → **high.**
- [ ] **`CreatedAt` clobbered on in-place update.** For restatement updates via `UpdateRange`, EF writes a **full-row** `UPDATE` — the stub entity MUST carry the original `Id` **and** `CreatedAt`, else `CreatedAt` → `default(DateTime)`. → **high.** See [data-parsing.md](data-parsing.md).
- [ ] **Cascade behavior.** `OnDelete(...)` set deliberately; child rows cascade with their parent. → **medium.**
- [ ] **Read-then-write race where an upsert is needed.** Check-then-insert on a table with concurrent writers (read markers, on-demand imports) → use `INSERT ... ON CONFLICT DO NOTHING` (see `DashboardReadRepository`) or `ExecuteUpdate`, not a load-then-save. → **high.**

### 2.4 FMP & parsing → [fmp-integration.md](fmp-integration.md) · [data-parsing.md](data-parsing.md) · [FMP/CLAUDE.md](../../src/MarketPal.Infrastructure/ExternalApis/FinancialModelingPrep/CLAUDE.md)

- [ ] **`new HttpClient()` or FMP call outside `FmpClient`.** There is exactly ONE client. Anything else → **high.**
- [ ] **Decimal parse without `NumberStyles.Float`.** FMP ships scientific notation (`4.44e-16`). CSV string→decimal MUST go through `ParseDecimal(...)`; JSON decimals through `Clamp(...)`. A raw `decimal.Parse` / `Convert.ToDecimal` → **high** (parse failure or overflow).
- [ ] **Numeric not clamped to the DB precision.** Every FMP numeric goes through `Clamp`/`ParseDecimal` at the entity's precision. → **medium/high.**
- [ ] **Restatement hash missing/weakened.** Bulk financial-statement imports (Income/Balance/CashFlow) MUST use `FinancialStatementHasher.Compute(...)` + the three-branch flow (insert / skip-if-hash-matches / update-if-mismatch). A "key exists → skip" check silently drops restatements. Do NOT change `FinancialStatementHasher.FormatValue`/`IgnoredProperties` without preserving hash stability (decimal `1.5m`==`1.50m`, `Kind`-agnostic dates, alphabetical property order). → **high.**
- [ ] **Bulk import will OOM.** Large FMP CSV read with `GetStringAsync` instead of streaming (`HttpCompletionOption.ResponseHeadersRead` + `CsvReader`); OR batched save without `ClearChangeTracker()` after each `SaveChangesAsync`; OR full-entity loads for existence checks instead of projected keys. Any one → **critical/high.** See [Application/CLAUDE.md](../../src/MarketPal.Application/CLAUDE.md) "Memory pressure" and [Persistence/CLAUDE.md](../../src/MarketPal.Infrastructure/Persistence/CLAUDE.md) "Bulk inserts".
- [ ] **Worker job bypasses `SendInNewScope`.** Every command from `JobRunner` MUST dispatch via `SendInNewScope<T>(...)` (fresh scope → fresh `DbContext`), or the tracker grows for the whole job. → **high.** See [Worker/CLAUDE.md](../../src/MarketPal.Worker/CLAUDE.md).
- [ ] **New 13F / institutional-ownership field assumed, not curl-verified.** These endpoints have the worst field-naming inconsistencies (`securityCusip` not `cusip`, `value` in whole USD, `portfolioSize` = position count). A DTO field added without curl evidence → **medium.**

### 2.5 Security → [architecture.md](architecture.md) · [Controllers/CLAUDE.md](../../src/MarketPal.Api/Controllers/CLAUDE.md)

- [ ] **IDOR — every user-scoped query MUST be keyed by the JWT user id.** Get the id via `TryGetUserId(out var userId)` (returns `Unauthorized()` when absent) and pass it into the query/command. The **data access itself** must filter by it — e.g. `GetByIdForUserAsync(watchlistId, userId, ct)`, not `GetByIdAsync(watchlistId)` followed by an in-memory owner check that's easy to forget. Reviewer test: *can user A pass user B's id/slug and get B's row?* If yes → **critical.**
- [ ] **Ownership leak via status code.** For owner-protected resources, a non-owner MUST get `404 Not Found`, not `403` — `403` confirms the resource exists. → **medium.**
- [ ] **Unbounded request collection.** Any endpoint accepting a list (`{ ids }`, `{ tickers }`, batch bodies) or a `limit` MUST cap it. Read-marker endpoints cap at ≤500 ids/call; highlight handlers use a `MaxLimit` const (e.g. `MaxLimit = 50`). A `limit` bound straight into `.Take(limit)` with no ceiling, or an uncapped `WHERE id IN (...)` → **high.**
- [ ] **`[Authorize]` present and not a committed toggle.** Every user-facing controller carries a class-level `[Authorize]`. A commented-out `[Authorize]` (the `FinancialsController` gets toggled locally for FE testing) MUST NOT be committed — restore it. New `[AllowAnonymous]` needs a justification. → **critical** if a protected endpoint ships open.
- [ ] **Secrets / PII in logs.** No API keys, JWTs, connection strings, passwords, or user email/holdings in log statements. FMP `ApiKey`, `ConnectionStrings__DefaultConnection` never logged. → **critical.**
- [ ] **SQL built by string concatenation.** Use LINQ / parameterized EF. Raw interpolated SQL into `FromSql`/`ExecuteSql` with user input → **critical.**

### 2.6 Reuse → [shared-utilities.md](shared-utilities.md)

- [ ] **Reinvented shared utility.** Before accepting new plumbing, check the catalog. Hand-rolled YoY math, `?properties=` filtering, restatement hashing, insider classification, user-id extraction, or translation duplicates an existing block. Flag re-implementation of: `YoyGrowthCalculator`, `PropertyFilter`, `FinancialStatementHasher`, `InsiderTradeClassifier`, `TryGetUserId`, `ISummaryLocalizer`. → **medium.**
- [ ] **New helper placed wrong.** Pure, used by 2+ handlers → `Application/Common/`. Used by one → keep it local (private static or the feature's `Helpers/` folder). → **nit.**
- [ ] **`PropertyFilter` single-DTO overload added.** Do NOT — the generic overload ambiguity silently no-ops on a `List<T>`. → **medium.**

### 2.7 API contracts → [Controllers/CLAUDE.md](../../src/MarketPal.Api/Controllers/CLAUDE.md)

- [ ] **DTO change = frontend breakage.** The FE (`marketpal-web`) keys on DTO field names and on literal enum/code values (`InsiderTradeClassifier` category/sentiment consts; AI `outlook`/`sentiment`). Renaming/removing a field, or changing a const value, without a coordinated FE change → **high.** Additive nullable fields are safe.
- [ ] **Nullability dishonesty.** A DTO field typed non-nullable that the handler can leave null (or vice-versa) misleads the FE. Chart numeric fields are `decimal?` (so `PropertyFilter` can null them); metadata (`Date`, `Period`, `FiscalYear`, `ReportedCurrency`) stays non-nullable. → **low/medium.**
- [ ] **Wrong result-flag → HTTP mapping.** Not-found → `404`; validation → `400`; uniqueness → `409`; create → `201 { id }`; update/delete → `204`. → **medium.**
- [ ] **Localization skipped.** New user-facing prose (AI summaries, company descriptions) must route through `ISummaryLocalizer` / the localized field, fail-open to English. → **medium.**

### 2.8 Tests → [testing.md](testing.md)

- [ ] **New behavior has no unit test.** A new handler / helper / classifier branch / parsing edge case ships without a test. Put it in the right project (Domain logic → `MarketPal.Domain.Tests`; handler with mocked deps or pure helper → `MarketPal.Application.Tests`; DB/EF behavior → `MarketPal.Integration.Tests`). → **medium** (high for money/restatement/security logic).
- [ ] **Wrong stack introduced.** xUnit + FluentAssertions + Moq are fixed. NSubstitute or a second framework alongside them → **medium.**
- [ ] **Test asserts nothing / is tautological.** → **low.**

### 2.9 Process / hygiene → [feature-workflow.md](feature-workflow.md)

- [ ] **Commit message.** Clean single line, one of `Feature add - …` / `Refactor - …` / `Docs - …` / `Fix - …`. **NEVER** a Claude signature or `Co-Authored-By` line. Flag any signature/co-author trailer for removal. → **medium** (must be fixed before merge).
- [ ] **Docs not updated with the change.** New endpoint → root CLAUDE.md endpoint table + `Controllers/CLAUDE.md`; new schema/entity → schema table + `Persistence/CLAUDE.md`; new shared helper → `Common/CLAUDE.md` + [shared-utilities.md](shared-utilities.md); new gotcha → the relevant CLAUDE.md. → **low/medium.**
- [ ] **`appsettings.Development.json`, `.env.deploy`, or `Fmp:ApiKey` committed.** These are gitignored — a secret in the diff → **critical.**
- [ ] **Rider `bin\Debug` backslash dirs** slipping past `.dockerignore`. → **nit.**

---

## 3. Reviewer output format

Report only confirmed issues, ordered by severity. Per finding:

```
[severity] path/to/File.cs:line — one-line problem statement
  Why it's wrong: <the concrete consequence — data loss / FE break / OOM / IDOR>
  Source of truth: <sibling doc §, or CLAUDE.md gotcha>
  Fix: <the minimal change>
```

- If the change is clean: say "No blocking issues" and list any nits separately.
- Do not restate the diff back to the author. Do not pad with generic praise.
- Prioritize: a single confirmed **critical** matters more than ten nits.

---

## 4. Quick refute-first prompts (use these before filing)

| You think… | Refute by checking… |
|---|---|
| "IDOR — no owner check" | Is the query the `…ForUserAsync` variant? Is `userId` passed into the SQL filter, not compared after load? |
| "Missing `[Authorize]`" | Is it class-level on the controller? Only a *committed* comment-out or `[AllowAnonymous]` counts. |
| "Missing `HasPrecision`" | Open the `{Entity}Configuration.cs` — is it set there (not the DbSet)? |
| "`DateTime.Kind` bug" | Is there a `SpecifyKind(..., Utc)` at the store/key site? Is the field actually `DateOnly` (exempt)? |
| "Will OOM" | Streaming CSV? `ClearChangeTracker()` after saves? `SendInNewScope` in the worker? Projected existence keys? |
| "Reinvented a utility" | Grep [shared-utilities.md](shared-utilities.md) — does the named block exist and fit exactly? |
| "DTO break" | Is the change additive-nullable (safe) or a rename/removal/const-value change (break)? |
| "Unbounded list" | Is there a `MaxLimit` const, a ≤500 cap, or a `.Take` with a ceiling upstream? |

Cross-checks: [architecture](architecture.md) · [database](database.md) · [fmp-integration](fmp-integration.md) · [data-parsing](data-parsing.md) · [shared-utilities](shared-utilities.md) · [testing](testing.md) · [feature-workflow](feature-workflow.md).
