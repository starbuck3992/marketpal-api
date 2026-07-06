# Database Principles

Rules for schema layout, EF Core configuration, and repository access in the Postgres persistence layer.
Applies to: coding agent + reviewer + humans

> Distilled from [`src/MarketPal.Infrastructure/Persistence/CLAUDE.md`](../../src/MarketPal.Infrastructure/Persistence/CLAUDE.md). That doc has the worked examples and the how-to; this doc has the MUST/NEVER rules. Add an entity end-to-end via [`docs/recipes/add-entity.md`](../recipes/add-entity.md). See also [`architecture.md`](./architecture.md), [`fmp-integration.md`](./fmp-integration.md), [`data-parsing.md`](./data-parsing.md), [`shared-utilities.md`](./shared-utilities.md), [`testing.md`](./testing.md), [`code-review.md`](./code-review.md), [`feature-workflow.md`](./feature-workflow.md).

---

## 1. Schema-per-domain

Every table lives in a named Postgres schema set via `ToTable("table", "schema")`. `AppDbContext` groups `DbSet<T>` by schema for visual structure only — the schema is set in the entity config, not the DbSet.

Existing schemas (from [`AppDbContext.cs`](../../src/MarketPal.Infrastructure/Persistence/AppDbContext.cs)):

| Schema | Purpose (one line) |
|---|---|
| `auth` | Identity/user table (`User`) + per-user preferences (e.g. `Language`). |
| `market` | Tradeable instruments and their quote/profile: `Stock`, `StockQuote`, `CompanyProfile`, `StockImportState`. |
| `financials` | FMP financial data keyed on a stock: statements (`IncomeStatement`, `BalanceSheet`, `CashFlowStatement`), metrics/ratios (`KeyMetrics(Ttm)`, `Ratios(Ttm)`), `RevenueProduct/GeographicSegmentation`, `InsiderTrade`, `AnalystEstimate`, `EarningsCalendar`. |
| `news` | Editorial content per stock: `StockNews`, `PressRelease`. |
| `watchlist` | User-owned lists and their members: `Watchlist`, `WatchlistStock`. |
| `notable` | Curated ~30 13F investors: `NotableInvestor`, `InvestorPortfolio`, `InvestorPerformance`, `InvestorSector`. |
| `investors` | Generic 13F filer graph: `Filer`, `Person`, `FilerHolding`, `FilerSector`, `FilerPerformance`. |
| `portfolio` | Per-user holdings: `PortfolioHolding`. |
| `ai` | Shared AI summaries + per-user unlocks: `AiSummary`, `AiSummaryUnlock`. |
| `dashboard` | Per-user dashboard state: `DashboardRead` (read markers). |
| `alerts` | User-defined alerts on stocks + the evaluation engine: `Alert` (single table, `Type` discriminator), `AlertFire` (Pending firings, UNIQUE `(AlertId, EventKey)`), `AlertWatermark` (per-`(StockId, DataType)` eval cursor), `AlertEvalState` (per-alert rising-edge memory). |
| `reports` | Generated `Report` documents. |
| `usage` | Cross-cutting request telemetry: `UsageEvent`. |
| `billing` | Stripe subscription state: `Subscription`, `StripeWebhookEvent`. |

---

## 2. Decision test: does a new schema get created?

Ask: **is this a genuine data domain, or a presentation / cross-cutting concern?**

```
New table →
  Does it belong to an existing domain (FK-anchored to a table already in schema X,
    read/written together with X)?
    → YES: put it in schema X. Do NOT create a new schema.
  Is it a genuine new data domain (its own lifecycle, its own bounded set of tables)?
    → YES: new schema (e.g. investors/, billing/, notable/).
  Is it a generic cross-domain concern that references many domains but owns none
    (telemetry, read-state, generated artifacts, AI output)?
    → YES: it EARNS its own schema (see usage/, dashboard/, ai/, reports/).
```

- MUST NOT scatter a domain across schemas: `financials.*` all hang off `market.Stock` but stay in `financials`.
- A cross-cutting table (touches earnings AND insider AND stocks) MUST NOT live inside one of those domains' schemas — that couples the domain to a concern it doesn't own. Give it its own schema: `usage`, `dashboard`, `ai`.

---

## 3. Loose-coupled polymorphic tables vs real FK children

The codebase uses two shapes deliberately. Pick correctly.

**Polymorphic (type discriminator + opaque id, NO database FK to the target)** — use when one table serves rows from *multiple* domains and must not couple to their tables:
- `ai.ai_summaries` — `(SummaryType, TargetKey)` unique index; `SummaryType` ∈ Earnings/Insider, `TargetKey` opaque ([`AiSummaryConfiguration.cs`](../../src/MarketPal.Infrastructure/Persistence/Configurations/Ai/AiSummaryConfiguration.cs)).
- `usage.usage_events` — `(UsageType, TargetId, CreatedAt)`; `UsageType` is the request route template ([`UsageEventConfiguration.cs`](../../src/MarketPal.Infrastructure/Persistence/Configurations/Usage/UsageEventConfiguration.cs)).
- `dashboard.dashboard_reads` — `(UserId, ItemType, ItemId)` unique; `ItemId` is polymorphic across `financials.earnings_calendar` / `financials.insider_trades`, so there is **no FK to the event tables** — only the `UserId` FK to `auth.users` ([`DashboardReadConfiguration.cs`](../../src/MarketPal.Infrastructure/Persistence/Configurations/Dashboard/DashboardReadConfiguration.cs)).

Decision test for polymorphic:

```
Does the table reference rows from >1 domain / >1 physical table?
  YES → polymorphic: {Type} discriminator + opaque {Id}, unique index over the tuple,
        NO FK to the target tables. Keep a real FK only to single-domain anchors (e.g. UserId → auth.users).
  NO  → it belongs to exactly one parent table → real FK child table (below).
```

**Real FK child** — use when the row belongs to exactly one parent:
- `financials.income_statements` → `HasOne(e => e.Stock).WithMany(s => s.IncomeStatements)...OnDelete(Cascade)`.
- `ai.ai_summary_unlocks` → real FK to `ai.ai_summaries` (single parent) *and* a FK to `auth.users`.
- `investors.filers` → `Holdings`/`Sectors`/`Performance` all cascade from the filer.

MUST NOT add a real EF FK to a polymorphic target — you cannot FK a column that points at two different tables, and it defeats the loose coupling. Enforce integrity with the unique index + application logic instead.

---

## 4. EF config MUST-DOs

Every `IEntityTypeConfiguration<T>` in `Configurations/{Schema}/`:

- [ ] `builder.ToTable("snake_case", "schema")` — ALWAYS both args.
- [ ] `builder.HasKey(e => e.Id)`.
- [ ] `HasMaxLength(n)` on EVERY string property (add `IsRequired()` when non-null).
- [ ] `HasPrecision(p, s)` on EVERY decimal property. NEVER omit — omission yields Postgres default `numeric(18,2)`, which silently rounds/overflows.
- [ ] Unique index on the natural key via `HasIndex(e => new { ... }).IsUnique()`, most-selective column FIRST.
- [ ] Deliberate `OnDelete(...)` on every relationship.
- [ ] Enum stored as text: `HasConversion<string>().HasMaxLength(n)` (see `WatchlistStock.Reason`).

### Decimal precision/scale table (match the FMP `Clamp(...)` args in [`FmpClient.cs`](../../src/MarketPal.Infrastructure/ExternalApis/FinancialModelingPrep/FmpClient.cs) — see [`fmp-integration.md`](./fmp-integration.md))

| Use case | Precision/scale | Seen in |
|---|---|---|
| Absolute money, large (revenue, market cap, AUM) | `(24, 2)` | `IncomeStatement.Revenue`, `StockQuote.MarketCap`, `Filer.AssetsUnderManagement` |
| Whole share counts, very large | `(24, 0)` | `IncomeStatement.WeightedAverageShsOut` |
| Ratios / margins / percentages | `(18, 6)` | `Ratios.*Margin`, `IncomeStatement.Eps` |
| Per-share / price / Graham / target | `(18, 4)` | `StockQuote.Price/DayLow/DayHigh/Change`, `WatchlistStock.SellTarget/BuyTarget`, `InsiderTrade.Price` |
| Securities transacted/owned (fractional shares) | `(18, 4)` | `InsiderTrade.SecuritiesTransacted/SecuritiesOwned` |
| Bounded percentage (small magnitude) | `(8, 4)` | `StockQuote.ChangePct` |

If a new decimal doesn't fit a row above, pick the closest by magnitude/meaning and match the FMP clamp; don't invent a new scale casually.

### Unique index column order

Most-selective column leads (Postgres filters on the leading column):
- `(StockId, FiscalYear, Period)` for statements/ratios.
- `(StockId, Url, SecuritiesTransacted, TransactionDate, SecurityName)` for `InsiderTrade` — `StockId` MUST be in the key so cross-listed tickers (GOOGL/GOOG) don't collide on the same SEC filing.
- `(UserId, ItemType, ItemId)` for reads; `(UsageType, TargetId, CreatedAt)` for usage.

### Partial / directional indexes

Real precedents to reuse: `HasFilter("\"IsFeatured\" = true")` and `.IsDescending()` on `Filer` for hot list queries. Use a partial index when queries only ever hit a subset.

---

## 5. Repository conventions

Interfaces in `Application/Common/Interfaces/` as `I{Entity}Repository : IRepository<T>`; implementation in `Infrastructure/Persistence/Repositories/` as `{Entity}Repository : RepositoryBase<TEntity>, I{Entity}Repository`.

- `RepositoryBase<T>` provides `GetByIdAsync`, `GetByIdsAsync`, `Add`, `AddRange`, `Update`, `UpdateRange`, `SaveChangesAsync`, `ClearChangeTracker`. It does NOT provide `Remove` — add it on the specific repo when needed.
- Repositories return domain entities or typed projections — NEVER DTOs, NEVER anonymous types across the boundary. Entity→DTO mapping happens in the handler (see [`architecture.md`](./architecture.md)).

Read/write rules:

- MUST `.AsNoTracking()` on every read-only query.
- Hot paths that only need ids/keys MUST project, not load full entities: `GetHoldingStockIdsAsync` / `GetStockIdsAsync` → `List<Guid>`; `GetTickerIdMapAsync` → `Dictionary<string,Guid>`; existence checks → project then `.ToHashSet()`. Returning full entities for existence checks is the #1 OOM cause.
- Set-based writes MUST use `ExecuteUpdateAsync` / `ExecuteDeleteAsync` (single SQL, bypasses the change tracker) instead of load-mutate-save. Precedents: `DashboardReadRepository.RemoveReadsAsync` (`ExecuteDeleteAsync`); `AiSummaryRepository`, `FilerHoldingRepository`, `UserRepository` (`ExecuteUpdateAsync`).
- Bulk inserts (worker/imports): chunk at 2000 and call `ClearChangeTracker()` after each batch (see Persistence CLAUDE.md and [`src/MarketPal.Worker/CLAUDE.md`](../../src/MarketPal.Worker/CLAUDE.md)).

### Upsert: EF has no native upsert

For race-safe idempotent inserts, MUST use raw `INSERT ... ON CONFLICT (...) DO NOTHING` via `_context.Database.ExecuteSqlRawAsync(...)` with parameterized args — never string-interpolate values into SQL.

Canonical example: `DashboardReadRepository.MarkReadAsync` ([`DashboardReadRepository.cs`](../../src/MarketPal.Infrastructure/Persistence/Repositories/DashboardReadRepository.cs)) — builds one parameterized multi-row `INSERT ... ON CONFLICT ("UserId","ItemType","ItemId") DO NOTHING`; the affected-row count is exactly the number of rows newly marked, and concurrent double-submits can't 500 on the unique index.

> For the FMP restatement flow (update-in-place stubs that MUST carry original `Id` + `CreatedAt`) see the Persistence CLAUDE.md "Bulk updates that restate existing rows" section and [`fmp-integration.md`](./fmp-integration.md).

---

## 6. Migration discipline

Generate from solution root (see Persistence CLAUDE.md for the full command):
`dotnet ef migrations add {Name} --project src/MarketPal.Infrastructure --startup-project src/MarketPal.Api`.

- MUST be one logical change per migration. NEVER bundle unrelated schema edits.
- Name = verb + noun, PascalCase: `AddWatchlists`, `AddDashboardReads`, `InsiderTradesAddStockIdToUniqueIndex`, `WidenUsageEventUsageType`.
- MUST review the generated `.cs` before committing — EF sometimes emits column reorders or default-value rewrites.
- NEVER edit a migration already applied to production. Add a new one.
- Migrations are applied on app startup in production (`Program.cs`) and ship with the next deploy automatically.
- Adding an entity MUST also add its `DbSet<T>` to `AppDbContext` (config is auto-discovered, DbSet is not) — a missing DbSet silently un-binds the entity.

---

## Reviewer quick checklist

- [ ] `ToTable(name, schema)` set; entity in the right schema per §2.
- [ ] Polymorphic vs FK-child choice matches §3 (no FK to a polymorphic target).
- [ ] Every string `HasMaxLength`; every decimal `HasPrecision` matching the §4 table.
- [ ] Unique natural-key index, most-selective column first; deliberate `OnDelete`.
- [ ] Reads `AsNoTracking`; id/key hot paths projected; set writes use `Execute*Async`; upserts use `ON CONFLICT DO NOTHING`.
- [ ] One logical change per migration, verb+noun name, generated `.cs` reviewed, `DbSet<T>` added.
- [ ] Commit message is a clean single line (`Feature add - ...`, `Refactor - ...`, `Docs - ...`) with NO Claude signature / Co-Authored-By line.
