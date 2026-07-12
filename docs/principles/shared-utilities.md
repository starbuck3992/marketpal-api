# Shared Utilities — Reuse Catalog

A catalog of the cross-cutting building blocks that already exist. Reach for these before writing new plumbing.
Applies to: coding agent + reviewer + humans

> **RULE — Check this catalog before writing any cross-cutting code.**
> If a block below already does the job, reuse it. Do NOT hand-roll YoY math, property filtering, hashing,
> insider classification, user-id extraction, translation, structured AI calls, or dashboard source/read logic.
> A reviewer MUST flag any re-implementation of a listed block.

## When to add vs. reuse (decision checklist)

1. Does a block below already cover it? → **reuse it.**
2. New helper, used by **2+ handlers**, pure transformation (no I/O, no DB, no HTTP)? → add to `src/MarketPal.Application/Common/`.
3. Used by only **one** handler? → keep it local (private static method on the handler, or a `Helpers/` file in that feature folder — e.g. `InsiderTradeClassifier` lives in `Financials/Helpers/`).
4. Reflection-based per-type work? → cache it in a `static readonly ConcurrentDictionary<Type, …>` (pay the cost once per type). See [Common/CLAUDE.md](../../src/MarketPal.Application/Common/CLAUDE.md).

Deep prose on each Common helper lives in [Common/CLAUDE.md](../../src/MarketPal.Application/Common/CLAUDE.md) — this file is the index + decision rules; do not duplicate that prose here.

---

## Persistence

### `IRepository<T>` + `RepositoryBase<TEntity>`
- **What**: The shared CRUD contract (`GetByIdAsync`, `GetByIdsAsync`, `Add`, `AddRange`, `Update`, `UpdateRange`, `SaveChangesAsync`, `ClearChangeTracker`) and its abstract EF base.
- **When**: Every repository. New repo = `{Entity}Repository : RepositoryBase<TEntity>, I{Entity}Repository`; interface inherits `IRepository<TEntity>`.
- **Path**: `src/MarketPal.Application/Common/Interfaces/IRepository.cs` · `src/MarketPal.Infrastructure/Persistence/Repositories/RepositoryBase.cs`
- **Note**: `Remove` is NOT on the base — add it per-repo when needed. On bulk loops, call `ClearChangeTracker()` after each batched `SaveChangesAsync` or you WILL OOM. See [Persistence/CLAUDE.md](../../src/MarketPal.Infrastructure/Persistence/CLAUDE.md) and [database.md](database.md).

### `IStockRepository.GetTickerIdMapAsync`
- **What**: `Task<Dictionary<string, Guid>>` mapping tickers → stock ids via `AsNoTracking` projection.
- **When**: Any handler that needs ticker→Id lookups (bulk imports, dashboard, financials) and does NOT need full `Stock` entities.
- **Path**: `src/MarketPal.Application/Common/Interfaces/IStockRepository.cs`
- **Note**: Prefer this over `GetByTickersAsync(...)` on hot/bulk paths — loading full entities for an id map is the #1 OOM cause. See [database.md](database.md).

---

## Data transformation (Application/Common)

### `YoyGrowthCalculator`
- **What**: Reflection-based Year-over-Year growth. `WithGrowth(...)` maps entities → DTOs and fills each `{X}YoyGrowth` field.
- **When**: A query returns time-series financial data (Income/Balance/CashFlow/KeyMetrics/Ratios) and the FE wants growth alongside raw values.
- **Path**: `src/MarketPal.Application/Common/YoyGrowthCalculator.cs`
- **Note**: Fetch `limit + N` extra rows (1 for FY, 4 for quarter) so the oldest visible row can pair to its prior year; `WithGrowth` trims back to `limit`. Prior-year `0`/missing → growth stays `null` (never `Infinity`/`0%`).

### `PropertyFilter`
- **What**: Nulls out non-requested `decimal?` fields on DTOs for `?properties=Revenue,NetIncome` partial payloads.
- **When**: An endpoint accepts a `properties` query param to narrow which fields are populated.
- **Path**: `src/MarketPal.Application/Common/PropertyFilter.cs`
- **Note**: Call as `PropertyFilter.Apply(dtos, PropertyFilter.Normalize(request.Properties))`. Only `decimal?` is filterable; metadata (`Date`/`Period`/`FiscalYear`/`ReportedCurrency`) is preserved; `{X}YoyGrowth` auto-included with its base. There is NO single-DTO overload — do not add one (overload-ambiguity trap). See [data-parsing.md](data-parsing.md).

### `FinancialStatementHasher`
- **What**: Stable SHA-256 hex over the FMP-sourced fields of a statement DTO **or** entity (`Compute<T>(value)`).
- **When**: An import handler ingests data FMP may restate (Income/Balance/CashFlow) — hash incoming, compare to persisted `Hash`, then skip/update/insert.
- **Path**: `src/MarketPal.Application/Common/FinancialStatementHasher.cs`
- **Note**: Internal-only fields (`Id`, `StockId`, `Symbol`, `CreatedAt`, `UpdatedAt`, `Hash`, `Stock`) are excluded so DTO and entity hash identically. Do NOT change decimal/date formatting or the delimiter without re-reading the stability guarantees in [Common/CLAUDE.md](../../src/MarketPal.Application/Common/CLAUDE.md). See [fmp-integration.md](fmp-integration.md).

### `EarningsSurpriseCalculator`
- **What**: `SurprisePct(actual, estimated)` → `(actual − estimated) / |estimated| × 100`, rounded 2dp.
- **When**: Computing earnings beat/miss — earnings list query AND the AI-summary gather step.
- **Path**: `src/MarketPal.Application/Common/EarningsSurpriseCalculator.cs`
- **Note**: Returns `null` when either input is null or estimate is `0` (no divide-by-zero / meaningless infinities).

### `InsiderTradeClassifier`
- **What**: Static pure maps from raw FMP insider fields to FE labels: `GetCategory`, `GetSentiment`, `GetTransactionValue`, `GetPercentageOfHoldings`, `GetFormTypeBase`.
- **When**: Mapping insider trade entities → DTOs, or filtering open-market vs. option/award/gift.
- **Path**: `src/MarketPal.Application/Financials/Helpers/InsiderTradeClassifier.cs` (feature-local `Helpers/`, NOT `Common/`).
- **Note**: Category/sentiment values are `public const string` (e.g. `CategoryOpenMarketBuy`, `SentimentBullish`) the FE keys on — never rename without coordinating FE. `GetFormTypeBase` strips the `/A` suffix so `4` and `4/A` filter alike.

---

## AI generation & localization

### `IAnthropicClient` + `AiModelTier` + `GenerateStructuredAsync`
- **What**: The ONLY seam for talking to Claude from Application. `GenerateStructuredAsync<TResponse>(...)` forces `tool_use` so the response shape is guaranteed by `inputSchema`. `AiModelTier` picks the model without leaking names: `Default` (config `Anthropic:Model`) / `Cheap` (config `Anthropic:TranslationModel`).
- **When**: Any structured LLM call — summaries, translation, reports.
- **Path**: `src/MarketPal.Application/Common/Interfaces/IAnthropicClient.cs` (impl `src/MarketPal.Infrastructure/ExternalApis/Anthropic/AnthropicClientWrapper.cs`, DI singleton).
- **Note**: NEVER reference the Anthropic SDK or model-name strings in Application — go through this interface and `AiModelTier`. Use `Cheap` for translation-grade work. See [fmp-integration.md](fmp-integration.md) for the external-client boundary pattern.

### `TokenCosts`
- **What**: Central constants for tokens debited per AI feature: `EarningsSummary`, `InsiderSummary`, `GenerateWatchlistWeekly`.
- **When**: Any handler that spends a user's `TokenBalance`.
- **Path**: `src/MarketPal.Application/Common/TokenCosts.cs`
- **Note**: Debit atomically via `IUserRepository.TryDebitTokensAsync` BEFORE the expensive work; refund via `AddTokensAsync` on any later exception. Idempotent reads (already-unlocked) are FREE — the user already paid.

### `AiSummary` + `AiSummaryUnlock` (generate-once, cache-global, unlock-per-user) + `AiSummaryTypes`
- **What**: The shared-summary machinery. `AiSummary` = one summary generated once and shared by all users, keyed by unique index `(SummaryType, TargetKey)` — English canonical in `Content`, lazy Czech in `ContentCs`. `AiSummaryUnlock` = one row per `(UserId, AiSummaryId)`; its presence makes that user's future views free. `AiSummaryTypes` = the canonical `SummaryType` constants (`Earnings`, `Insider`).
- **When**: Any per-event AI summary. Flow: `IAiSummaryRepository.FindAsync(type, targetKey)` → if missing, generate + `AddSummary`; charge via `TokenCosts` unless `IsUnlockedAsync`; record access with `AddUnlock`.
- **Path**: `src/MarketPal.Domain/Ai/AiSummary.cs` · `src/MarketPal.Domain/Ai/AiSummaryUnlock.cs` · `src/MarketPal.Application/Common/AiSummaryTypes.cs` · repo `src/MarketPal.Application/Common/Interfaces/IAiSummaryRepository.cs`.
- **Note**: Use `AiSummaryTypes.*` constants, never string literals. `TargetKey` is loose-coupled (e.g. `"{stockId}:{yyyy-MM-dd}"`) with NO FK to the event — summaries survive source-row restatement. For list flags use `GetExistingTargetKeysAsync` / `GetUnlockedTargetKeysAsync`.

### `ISummaryLocalizer` (English-canonical + lazy Czech, prose-only)
- **What**: `LocalizeAsync<T>(summary, language, ct)` returns the summary's content in the caller's language. English served as-is; for Czech it translates once via `AiModelTier.Cheap`, persists to `AiSummary.ContentCs` (`SetContentCsAsync`), and reuses it — caching globally.
- **When**: BOTH the POST (generate/unlock) and GET (read) paths of every AI-summary handler, right before returning content.
- **Path**: `src/MarketPal.Application/Ai/ISummaryLocalizer.cs` (impl `SummaryLocalizer.cs`, DI scoped).
- **Note**: Translates PROSE ONLY (`summary`/`highlights`/`pros`/`cons`); code fields (`outlook`/`sentiment` = Bullish/Bearish/Neutral) are copied verbatim so the FE keeps keying on them. **Fail-open**: on translation error, return the English text — never fail the request.

### `ITranslationService`
- **What**: `TranslateToCzechAsync(text, ct)` — a plain-text (non-summary) English→Czech translator. Implemented by `AnthropicTranslationService` (Claude at `AiModelTier.Cheap` = `Anthropic:TranslationModel`) — the SAME provider as the summary path (`ISummaryLocalizer` → `IAnthropicClient`), so there is one translation vendor + prompt style.
- **When**: Translating standalone prose that is NOT an `AiSummary` JSON payload (e.g. company `Description` → `DescriptionCs`). For summary JSON use `ISummaryLocalizer` instead.
- **Path**: `src/MarketPal.Application/Common/Interfaces/ITranslationService.cs` (impl `src/MarketPal.Infrastructure/ExternalApis/Anthropic/AnthropicTranslationService.cs`, DI singleton).
- **Note**: The service itself is NOT fail-open — the caller owns fail-open + lazy `DescriptionCs` caching (see the `GetStockByTicker` handler's `ResolveDescriptionAsync`). Both company descriptions and AI summaries translate via Claude Haiku (consolidated from a former OpenAI split — one vendor, one `Anthropic:*` config).

---

## Dashboard

### `IDashboardSourceResolver` + `DashboardSource`
- **What**: `ResolveAsync(userId, watchlistId, ct)` → `DashboardSource(bool Found, List<Guid> StockIds)`: the user's portfolio (default when `watchlistId` is null, always `Found`) or one owned watchlist.
- **When**: EVERY dashboard section (earnings, insider, future movers/13F) — put the portfolio-or-watchlist + ownership check here, not in the handler.
- **Path**: `src/MarketPal.Application/Dashboard/IDashboardSourceResolver.cs` (impl `DashboardSourceResolver.cs`, DI scoped).
- **Note**: `Found == false` ONLY when a watchlistId is given that the user doesn't own → controller returns `404` (don't leak existence). Portfolio source is always found (possibly empty).

### `DashboardRead` (per-user read state) + `DashboardItemTypes`
- **What**: Per-user read markers — presence of a `DashboardRead` row = read, absence = unread. Keyed by unique index `(UserId, ItemType, ItemId)`; `ItemId` is the underlying row id (EarningsCalendar.Id / InsiderTrade.Id). `DashboardItemTypes` = the canonical `ItemType` constants (`Earnings`, `Insider`).
- **When**: Any dashboard section that surfaces read/unread and mark-(un)read endpoints.
- **Path**: `src/MarketPal.Domain/Dashboard/DashboardRead.cs` · `src/MarketPal.Application/Common/DashboardItemTypes.cs` · repo `IDashboardReadRepository`.
- **Note**: Use `DashboardItemTypes.*` constants, never literals. Loose-coupled (no FK; `ItemId` is polymorphic) — a deleted source row may leave a harmless dangling marker.

---

## API layer

### `TryGetUserId` (controller helper)
- **What**: `private bool TryGetUserId(out Guid userId)` — parses the `ClaimTypes.NameIdentifier` JWT claim into a `Guid`.
- **When**: Every user-scoped controller endpoint: `if (!TryGetUserId(out var userId)) return Unauthorized();`.
- **Path**: private method at the bottom of each controller (canonical copy in `src/MarketPal.Api/Controllers/WatchlistController.cs`).
- **Note**: This is a per-controller copied helper, NOT a base-class method — copy it verbatim into a new user-scoped controller. Never re-derive the user id inline from `User.FindFirstValue(...)`. See [Controllers/CLAUDE.md](../../src/MarketPal.Api/Controllers/CLAUDE.md).

### Comma-separated array model binder
- **What**: `CommaSeparatedArrayModelBinderProvider` — binds `?properties=A,B,C` into a `string[]` (splits on `,`, trims, drops empties).
- **When**: Any query param that is a CSV list. Just declare `[FromQuery] string[]? properties` — the binder handles it (registered in `Program.cs`).
- **Path**: `src/MarketPal.Api/Binders/CommaSeparatedArrayModelBinderProvider.cs`
- **Note**: NEVER `Split(',')` a query string by hand in a controller or handler. See [Controllers/CLAUDE.md](../../src/MarketPal.Api/Controllers/CLAUDE.md).

---

## Cross-links

- [architecture.md](architecture.md) — layer boundaries (why AI/translation/EF live behind interfaces).
- [database.md](database.md) — repository + bulk-import + OOM-avoidance rules.
- [fmp-integration.md](fmp-integration.md) — external-client boundary and FMP restatement handling.
- [data-parsing.md](data-parsing.md) — DTO shaping, `PropertyFilter`, decimal handling.
- [feature-workflow.md](feature-workflow.md) · [testing.md](testing.md) · [code-review.md](code-review.md)
- Recipes: [add-endpoint](../recipes/add-endpoint.md) · [add-entity](../recipes/add-entity.md) · [add-fmp-method](../recipes/add-fmp-method.md) · [add-worker-job](../recipes/add-worker-job.md)

> **Commits**: single-line, prefixed — `Feature add - …`, `Refactor - …`, `Docs - …`.
> NEVER add a Claude signature or `Co-Authored-By` line.
