# MarketPal API — Architecture Guide

## What This Project Is

A SaaS stock market data aggregator API built with .NET 10. It ingests bulk data from Financial Modeling Prep (FMP) into a PostgreSQL database and exposes it via a REST API. The frontend (separate repo: `marketpal-web`) is a Nuxt/Vue app.

---

## Solution Structure

```
src/
  MarketPal.Domain/          # Entities, no dependencies
  MarketPal.Application/     # Use cases, interfaces, DTOs — no EF Core, no HTTP
  MarketPal.Infrastructure/  # EF Core, repositories, FMP HTTP client
  MarketPal.Api/             # ASP.NET Core minimal API, DI wiring, endpoints

tests/
  MarketPal.Domain.Tests/
  MarketPal.Application.Tests/
  MarketPal.Integration.Tests/
```

Dependency direction: `Api → Infrastructure → Application → Domain`
`Application` must never reference `Infrastructure`. `Domain` has no references.

---

## Per-module guidance

Each major module has its own `CLAUDE.md` with conventions, gotchas, and reasoning specific to that area. Claude Code auto-loads these when files in that directory are touched. **Read them before working in that area** and **update them when you change a pattern there**.

| Module | File | Covers |
|---|---|---|
| Application layer | `src/MarketPal.Application/CLAUDE.md` | CQRS, DTOs, query/command structure |
| Shared utilities | `src/MarketPal.Application/Common/CLAUDE.md` | `YoyGrowthCalculator`, `PropertyFilter`, `InsiderTradeClassifier` |
| FMP client | `src/MarketPal.Infrastructure/ExternalApis/FinancialModelingPrep/CLAUDE.md` | JSON vs CSV, decimal clamping, response DTOs |
| Persistence | `src/MarketPal.Infrastructure/Persistence/CLAUDE.md` | EF configs, repositories, migrations |
| API controllers | `src/MarketPal.Api/Controllers/CLAUDE.md` | Endpoint conventions, auth, error responses |
| Worker | `src/MarketPal.Worker/CLAUDE.md` | JobRunner pattern, Cloud Run Jobs |
| Investors pipeline | `docs/investors/pipeline.md` | 13F data flow, GCP jobs, lazy imports — with diagrams |

## Recipes (step-by-step playbooks)

Concrete walkthroughs for common additions. Use these when adding new things — they save a lot of back-and-forth and keep everything consistent.

| Task | File |
|---|---|
| Add a new API endpoint | `docs/recipes/add-endpoint.md` |
| Add a new FMP client method | `docs/recipes/add-fmp-method.md` |
| Add a new domain entity (with migration) | `docs/recipes/add-entity.md` |
| Add a new worker job | `docs/recipes/add-worker-job.md` |

---

## Architecture: Clean Architecture + lightweight CQRS

### Layer rules

**Domain** (`MarketPal.Domain`)
- Plain C# entities inheriting `BaseEntity` (Id, CreatedAt, UpdatedAt)
- No EF Core attributes, no business logic methods yet
- Entities live in folders by schema: `Market/`, `Financials/`, etc.

**Application** (`MarketPal.Application`)
- One folder per feature: `DataImport/`, `Market/`, etc.
- CQRS with MediatR: each operation is a `record` implementing `IRequest<T>`
- Handler in same folder as query/command
- Interfaces for everything Infrastructure provides: `IStockRepository`, `IFmpClient`, etc.
- DTOs live in `Common/Models/` — never expose domain entities directly
- No EF Core. No HttpClient. No infrastructure concerns whatsoever.

**Infrastructure** (`MarketPal.Infrastructure`)
- EF Core `AppDbContext` with `ApplyConfigurationsFromAssembly`
- Entity configurations in `Persistence/Configurations/{Schema}/`
- Repositories implement Application interfaces, return domain entities
- External API clients in `ExternalApis/{ProviderName}/`
- Migrations in `Persistence/Migrations/`
- DI registration in `DependencyInjection.cs`

**Api** (`MarketPal.Api`)
- Minimal API endpoints only — no business logic
- Receives request → sends MediatR command/query → returns result
- CORS configured via `Cors__AllowedOrigins__0` env var (double underscore = nested config)
- Scalar API reference available at `/scalar/v1` in Development

---

## CQRS Pattern

Every operation follows this structure:

```
Application/{Feature}/Commands/{OperationName}/
  {OperationName}Command.cs      # public record FooCommand(...) : IRequest;
  {OperationName}Handler.cs      # public class FooHandler(IDep dep) : IRequestHandler<FooCommand>

Application/{Feature}/Queries/{OperationName}/
  {OperationName}Query.cs        # public record FooQuery(...) : IRequest<FooDto?>;
  {OperationName}Handler.cs
```

Handlers use **primary constructor injection**. Keep handlers thin — orchestrate, don't implement.

---

## Repository Pattern

- Interfaces in `Application/Common/Interfaces/` — named `I{Entity}Repository`
- Base: `RepositoryBase` in Infrastructure handles common EF operations
- Repositories return domain entities, not EF proxies or DTOs
- Mapping from entity → DTO happens in the handler, not the repository
- For queries that only need a few fields, repositories can use projection (`.Select()`) to avoid loading unused data — but still return typed results, not anonymous types

---

## Database

**PostgreSQL** (Cloud SQL, us-central1). Schema-per-domain:

| Schema | Purpose |
|--------|---------|
| `market` | tradeable instruments + their quote/profile/history — `stocks` (`AssetType` discriminator Stock/Etf/Index; ^SP500TR seeded as Index and excluded from equity surfaces), `stock_quotes`, `company_profiles`, `historical_prices` (daily EOD series, unique `(StockId, Window, Date)`; powers the S&P 500 benchmark, extensible to more indices/windows), `symbol_changes` (ticker-rename history from FMP, unique `(OldSymbol, NewSymbol)`; feeds `SymbolChangeResolver` so 13F imports link renamed tickers) |
| `financials` | income statements, balance sheets (planned) |
| `news` | articles, sentiment (planned) |
| `portfolio` | per-user holdings — the stocks a user owns (tickers only for now) |
| `watchlist` | user watchlists (planned) |
| `auth` | identity — `users`: a single row may carry **both** an email/password login and a linked Discord identity (nullable `Email`/`PasswordHash`/`DiscordId`, each behind a *filtered* unique index so one-credential users don't clash on NULLs). `DeletedAt` (nullable) marks an anonymized/deleted account — a tombstone with scrambled `deleted_*` identifiers that auth lookups exclude. Also holds token balance + entitlement (Patreon/Stripe) state. |
| `investors` | curated 13F investors — filers, persons (managers), per-quarter holdings, sectors, performance (+ `performance_points`: per-quarter return/AUM series; `filings`: 13F filing events for the "just filed" strip + auto-resync — full history backfilled per-quarter during filer sync (from the dates endpoint, `FilingDate` null), enriched with real filing dates by the daily `check-13f-filings` job when caught live; `stock_holders` + `stock_positions_summaries`: ALL-institutions reverse view per stock, lazily imported per quarter) |
| `ai` | shared AI summaries (generated once per event, e.g. earnings, insider activity; English-canonical `Content` + a lazily-filled Czech `ContentCs`, both shared across users) + per-user unlock records |
| `dashboard` | per-user dashboard state — `dashboard_reads`: read markers (presence = read) keyed `(UserId, ItemType, ItemId)`, generic over section (`Earnings`/`Insider`/`Filing`, `ItemId` = the row's id) |
| `alerts` | user-defined alerts on stocks + the evaluation engine — `alerts`: one row per alert (`Type` discriminator: `MetricThreshold` = MetricName/Operator/ThresholdValue/Frequency, `ReportEvent` = EventType), FK to `market.stocks` + `auth.users`. `alert_fires`: recorded firings (Pending queue for delivery; UNIQUE `(AlertId, EventKey)` = exactly-once). `alert_watermarks`: per-`(StockId, DataType)` evaluation cursor. `alert_eval_states`: per-alert transition memory (rising-edge). The `evaluate-alerts` worker job (watermark-driven pull) records fires; the `deliver-alert-fires` worker job drains Pending fires to email (Resend) + Discord DM with backoff retry (`AttemptCount`/`NextAttemptAt`/`LastError`) |

All entity configurations must set `ToTable("table_name", "schema_name")`.
Use `HasPrecision` for all decimal columns. Use `HasMaxLength` on all strings.

**Migrations**: run from solution root:
```bash
dotnet ef migrations add MigrationName \
  --project src/MarketPal.Infrastructure \
  --startup-project src/MarketPal.Api
```

---

## External Data: Financial Modeling Prep (FMP)

- Bulk profile endpoint returns **CSV** (not JSON) — use CsvHelper for parsing
- Some numeric fields arrive in scientific notation (e.g. `4.44e-16`) — always parse decimals with `NumberStyles.Float`
- FMP CSV headers are lowercased for matching: `PrepareHeaderForMatch = args => args.Header.ToLower()`
- Internal response DTOs live in the same file as the client (`FmpClient.cs`) and are `internal`
- Base URL configured via `Fmp:BaseUrl` in appsettings, API key via `Fmp:ApiKey` (gitignored in Development)

---

## API Endpoints (current)

| Method | Path | Description |
|--------|------|-------------|
| GET | `/health` | Health check |
| GET | `/stocks/{ticker}` | JWT. Single stock — full detail (Stock + Quote + Profile). `description` is localized to the caller's language (English canonical; Czech lazily translated + cached on first request). The old `descriptionCs` field is gone — read `description`. |
| GET | `/stocks/search?query=` | Search by ticker or name, min 2 chars, returns 20 results |
| GET | `/stocks/{ticker}/investors` | JWT. Tracked investors currently holding this stock (latest quarter, sold-out filtered out). Carries `pctHeldByInstitutions` + per-holder `ownershipPct` (both null when the stock has no quote/shares-outstanding; computed from `StockQuote.SharesOutstanding`, itself approximated as MarketCap/Price during import) |
| GET | `/stocks/{ticker}/investors/all?page=&pageSize=` | JWT. ALL institutional holders (reverse 13F, latest quarter), paged by position value desc. First request per (stock, quarter) lazily imports from FMP (~1 call/100 holders, capped 30 pages); curated investors carry non-null `slug`/`kind`/`displayName` (no "tracked" flag — the word is reserved for the future followed-investors feature). Top-level `summary` = FMP's all-institutions aggregate (true `ownershipPercent`, holder counts, put/call ratio). `404` unknown ticker |
| GET | `/stocks/{ticker}/investors/history` | JWT. Institutional ownership trend — per-quarter `holdersCount`/`totalShares`/`totalValueUsd`/`pctHeldByInstitutions` over **tracked/featured** filers, chronological. `404` unknown ticker; known-but-never-held → `200` with empty `points`. Pct uses *current* shares outstanding for all quarters (splits skew older points) |
| GET | `/stocks/{ticker}/investors/history/all` | JWT. Same shape, but the **ALL-institutions** trend from FMP's per-quarter positions-summary aggregate (`investors.stock_positions_summaries`) — `pctHeldByInstitutions` is FMP's true `ownershipPercent` (not the featured approximation). First request per stock lazily backfills the last 20 quarters of summaries (~1 FMP call/quarter), throttled per stock via `market.stock_import_state` (`StockPositionsHistory` data type, 1-day staleness). `404` unknown ticker |
| GET | `/investors?page=&pageSize=&orderBy=&filter=&featured=&tracked=&slim=` | JWT. Curated 13F investors list (Gridify paging/sorting: `aum`, `positionsCount`, `perf1y`, `name`). Items enriched with `topPositions` (top-5 chips), `portfolioValueUsd`, `changeQoQPct`/`changeYoYPct` (portfolio value vs 1/4 quarters back), `perfVsSpySinceInception`, `trackRecordYears` — computed per page via two batched holdings queries. `featured=true` (default) = the starred list; `tracked=true` = **all active filers we've synced** (featured + previously-featured, anyone with a performance row — overrides `featured`; powers the track-record scatter); `slim=true` skips the two holdings-enrichment queries |
| GET | `/investors/{slug}` | JWT. Investor detail — person or filer slug (AUM, style, bio, related managers) |
| GET | `/investors/{slug}/quarters` | JWT. Available `(year, quarter)` snapshots for this investor |
| GET | `/investors/{slug}/holdings?year=&quarter=&page=&pageSize=&orderBy=` | JWT. Holdings snapshot for a quarter (Gridify: `valueUsd`, `weightPct`, `changeInWeightPct`, `sharesDelta`) + sector allocation. Rows carry `reportedPrice` (FMP quarter-end price; null until the filer is resynced) + `yearLow`/`yearHigh` (from the stock's quote) |
| GET | `/investors/{slug}/holdings/{ticker}` | JWT. Single-holding detail (per-quarter trades incl. `reportedPrice`, avg buy price, unrealized gain) |
| GET | `/investors/{slug}/transactions?page=&pageSize=&orderBy=` | JWT. Portfolio-wide transaction feed — every changed holding across all stocks/quarters (Gridify: `year`, `quarter`, `valueUsd`, `changeInWeightPct`; default sort `year desc,quarter desc,valueUsd desc`) |
| GET | `/investors/{slug}/performance` | JWT. Performance scalars (1Y/3Y/5Y/inception, vs S&P 500, turnover, avg holding period) |
| GET | `/investors/{slug}/performance/series` | JWT. Cumulative quarterly return series vs S&P 500 — `{ points: [{ year, quarter, label, cumulativeReturnPct, spyCumulativeReturnPct }] }`, oldest first. Compounded from FMP's per-quarter `performancePercentage`; SPY derived as return − relativeToSP500. Empty until filers are resynced |
| GET | `/investors/performance/series` | JWT. Aggregate "our investors vs S&P 500" — equal-weighted mean of **all active tracked filers'** quarterly returns (the featured 10 **plus previously-featured filers** whose data is still in the DB — anyone `IsActive`, not just `IsFeatured`), compounded. Same shape. Outlier quarters (|return| > 300%, FMP inflow-as-return artifacts) are dropped from means and series |
| GET | `/investors/{slug}/performance/quarterly` | JWT. Per-quarter (non-cumulative) returns vs S&P 500 — `{ points: [{ year, quarter, label, returnPct, spyReturnPct }] }`, oldest first, same outlier filter as the series. Powers the FE's quarterly bar chart (its mock switches off automatically) |
| GET | `/investors/performance/stats` | JWT. "X of N investors beat the S&P 500" per horizon — `{ horizons: [{ period: "1Y"\|"3Y"\|"5Y"\|"SinceInception", beating, total }] }`; `total` counts only filers with data for that horizon. Same universe as the aggregate series (all active tracked filers, incl. previously-featured) |
| GET | `/portfolio` | JWT. The user's holdings (tickers only) |
| POST | `/portfolio/stocks` | JWT. Add tickers to holdings `{ tickers }` |
| DELETE | `/portfolio/stocks` | JWT. Remove tickers from holdings `{ tickers }` |
| GET | `/dashboard/earnings?watchlistId=&tickers=&page=&limit=` | JWT. Paged earnings for the dashboard source — portfolio by default, or a watchlist via `watchlistId` (all history + 14d ahead, newest first; optional ticker filter). `404` if the watchlist isn't the caller's. Returns `{ totalCount, items }`. Each item carries the matched report keys `fiscalYear`/`period` (null until the 10-Q/10-K is filed & imported; resolved at read time by matching announced revenue to a quarterly income statement within ±1%, restricted to a report whose period-end is within ~4 months before the announcement — announced EPS is a tiebreak only since it's often adjusted/non-GAAP) for deep-linking to the report endpoints below. |
| GET | `/dashboard/earnings/highlights?watchlistId=&limit=` | JWT. Slim recent-earnings strip for the dashboard source (portfolio default, or a watchlist via `watchlistId`). Each item carries `isRead`. |
| POST | `/dashboard/earnings/read` | JWT. Mark earnings rows as read `{ ids: [earningsId,…] }` (idempotent; ≤500 ids/call). Returns `{ count }` (newly marked). Each `/dashboard/earnings` item carries `isRead`. |
| DELETE | `/dashboard/earnings/read` | JWT. Clear the read marker on earnings rows (mark-as-unread) `{ ids }` (≤500 ids/call). Returns `{ count }` (removed). |
| POST | `/ai/earnings/{earningsId}/summary` | JWT. Generate/unlock the AI earnings summary — spends tokens; `402` if insufficient. (One `AiSummariesController` per-section endpoint.) |
| GET | `/ai/earnings/{earningsId}/summary` | JWT. Read an already-unlocked earnings summary (free) |
| POST | `/financials/income-statements?properties=` | Batch income statements — body `[{ ticker, fiscalYear, period }]` (period Q1–Q4/FY), each cell with YoY vs the prior year; `?properties=` CSV narrows fields (default all). Returns `[{ ticker, fiscalYear, period, data }]` (`data` null when there's no report for that cell). A one-item batch is a single full report. Pairs with the dashboard earnings' `fiscalYear`/`period`. |
| POST | `/financials/balance-sheets?properties=` | Batch balance sheets (same body/shape/behavior). |
| POST | `/financials/cash-flow-statements?properties=` | Batch cash-flow statements (same body/shape/behavior). |
| POST | `/financials/key-metrics?properties=` | Batch key-metrics (same; imports from FMP on demand per ticker). |
| POST | `/financials/ratios?properties=` | Batch ratios (same; imports from FMP on demand per ticker). |
| GET | `/dashboard/insider?watchlistId=&tickers=&page=&limit=` | JWT. Paged insider trades for the dashboard source — portfolio by default, or a watchlist via `watchlistId` (all history, newest filing first; optional ticker filter). `404` if the watchlist isn't the caller's. Returns `{ totalCount, items }` |
| GET | `/dashboard/insider/highlights?watchlistId=&limit=` | JWT. Slim conviction strip — most-significant-by-value **open-market** insider trades (purchases/sales only; RSU vesting, option exercises, awards & gifts excluded) in the last 90d filings, for the dashboard source (portfolio default, or a watchlist via `watchlistId`). Each item carries `isRead`. |
| POST | `/dashboard/insider/read` | JWT. Mark insider trades as read `{ ids: [insiderTradeId,…] }` (idempotent; ≤500 ids/call). Returns `{ count }` (newly marked). Each `/dashboard/insider` item carries `isRead`. |
| DELETE | `/dashboard/insider/read` | JWT. Clear the read marker on insider trades (mark-as-unread) `{ ids }` (≤500 ids/call). Returns `{ count }` (removed). |
| GET | `/dashboard/filings/highlights?limit=` | JWT. Recent 13F filings by the curated investors ("X just filed") — global, not portfolio-scoped; each item carries `isRead` + `isAmendment` and links via `slug` |
| POST | `/dashboard/filings/read` | JWT. Mark filings as read `{ ids }` (idempotent; ≤500). Returns `{ count }` |
| DELETE | `/dashboard/filings/read` | JWT. Clear filing read markers `{ ids }`. Returns `{ count }` |
| POST | `/ai/insider/{insiderTradeId}/summary` | JWT. Generate/unlock the AI insider-activity summary (the stock's trades in the 90d up to this trade's transaction date) — spends tokens; `402` if insufficient. All same-day trades for the stock share one summary. |
| GET | `/ai/insider/{insiderTradeId}/summary` | JWT. Read an already-unlocked insider summary (free) |
| GET | `/auth/me` | JWT. Current user — includes `language` (locale code `"en"`/`"cs"`, defaults `"cs"`). |
| DELETE | `/auth/me` | JWT. Delete the current account by **anonymization** — scrambles all identifiers (email/discordId/username → random `deleted_*`), clears the password, revokes entitlement, stamps `DeletedAt` (which makes any outstanding JWT stop working), and **disables the user's alerts** so the evaluation/delivery engine stops notifying the scrambled contacts (the delivery drain also excludes deleted users). Other rows the user authored (portfolio, watchlists, subscriptions) are kept. `409` if a subscription is still active (`Active`/`Canceling`/`PastDue`) — cancel it first. `204` on success. |
| POST | `/auth/link/email` | JWT. Add an email + password login to the current account (for a Discord-only user). `{ email, password }`. `400` invalid email / weak password · `409` account already has an email, or the email is used by another account (no merging — the other account must be deleted first). `200` returns the updated user + refreshes the auth cookie. |
| POST | `/auth/link/discord` | JWT. Link a Discord account to the current account (for an email-only user) via the same OAuth `{ code, redirectUri }` flow as login. Keeps the existing username; adopts the Discord global name + avatar; honors the Patreon guild role (grants the Patreon entitlement). `409` account already has Discord, or that Discord identity belongs to another account. `200` returns the updated user + refreshes the auth cookie. |
| PUT | `/auth/language` | JWT. Set the user's UI/AI language `{ language }` (`"en"` or `"cs"`); `400` on unsupported. `204` on success. |
| GET | `/alerts` | JWT. List the caller's alerts (both kinds; each carries a `type` discriminator). |
| GET | `/alerts/metrics` | JWT. Catalog of alertable metric names, grouped by source (income/balance/cashflow/key-metrics/ratios, period-based, no TTM) — powers the metric-alert picker. |
| GET | `/alerts/{id}` | JWT. Single alert; `404` if not the caller's. |
| POST | `/alerts/metric` | JWT. Create a metric-threshold alert `{ ticker, metricName, operator, thresholdValue, frequency, deliveryChannels[], name }`. `201 { id }` · `400` invalid · `409` duplicate name/rule or alert limit. |
| POST | `/alerts/report` | JWT. Create a report-event alert `{ ticker, eventType (Earnings\|Insider), deliveryChannels[], name, generateAiSummary? (default true) }`. Same status codes as `/alerts/metric`. |
| PATCH | `/alerts/{id}` | JWT. Update editable fields `{ name?, isEnabled?, deliveryChannels?[], generateAiSummary? }` (the rule is immutable). `200` returns the updated alert · `404` · `409` duplicate name / active-alert limit. |
| DELETE | `/alerts/{id}` | JWT. Delete the caller's alert. `204` · `404` if not the caller's. |
| GET | `/alerts/fires?page=&limit=` | JWT. The caller's notification history — fired alerts newest-first, paged (limit ≤100, default 20). Returns `{ totalCount, items }`; each item carries alert name/ticker/type + the fire's snapshot values and `status` (`Pending`/`Sent`/`Failed`). |
| POST | `/admin/import/profiles` | Trigger FMP bulk import (unsecured, temporary) |
| POST | `/admin/import/symbol-changes?limit=` | Refresh `market.symbol_changes` from FMP's rename feed (append-only; dedups on `(oldSymbol, newSymbol)`). Also worker job `import-symbol-changes` — pulls the **full history** each run (`limit` default 10000; `?limit=` overrides). Returns `{ fetched, inserted }`. |
| POST | `/admin/investors/sync-list` | Sync the full FMP institutional-ownership filer list into `investors.filers` |
| POST | `/admin/investors/sync?cik=&maxQuarters=` | Sync 13F data (holdings, sectors, performance) for one filer — `cik` required, `maxQuarters` default 8. ⚠️ Production seeding needs a one-time **deep sync** (`maxQuarters=40`): `trackRecordYears` (scatter X axis), the Activity feed, and buy/sell chart markers only reach as far back as synced holdings — with the default 8, every investor shows ≤2y of track record. Performance series is exempt (full history in one call) |
| POST | `/admin/investors/seed-featured-persons` | Reconcile the curated set from `FeaturedPersonSeed` — upserts persons + features their filers, and **removes** persons no longer in the seed (un-featuring their filer). The persons table is seed-owned. Seed `PhotoUrl` null = keep enriched photo |
| POST | `/admin/investors/enrich-photos?force=` | Best-effort fill investor portraits from Wikipedia lead images (hotlinked, attribution stored per row — same pattern as FMP-hosted stock logos). Skips already-photographed persons unless `force`; ambiguous/missing articles reported in `noMatchSlugs` for manual seed overrides |
| POST | `/admin/investors/check-filings?lookbackDays=&maxPages=&sync=` | Scan FMP's latest-13F feed for curated-filer filings; records `investors.filings` and auto-resyncs affected filers (also a worker job: `check-13f-filings`) |
| POST | `/admin/import/stock-holders?symbol=&year=&quarter=&maxPages=` | Manually import/refresh the all-holders cache for one stock+quarter — a debug/smoke lever (`maxPages=1` for cheap tests). The reverse-13F view otherwise imports **lazily on first request**; there is no bulk pre-warm job (removed 2026-07 — first load per stock/quarter is slightly slow, then served from DB) |

### DTO philosophy
- `StockDetailDto` — rich, all fields from all 3 tables, nullable quote/profile fields
- `StockSearchResultDto` — lightweight (id, ticker, name, exchange, sector) for list/search views
- Never return domain entities from endpoints

### Localization (per-user language)
Every user has a `Language` preference (locale code `"en"`/`"cs"`, column on `auth.users`, NOT NULL, DB default `"cs"` — existing users were backfilled to `"cs"`). Set it via `PUT /auth/language`; read it from `/auth/me`.

**English is always the canonical AI generation.** Czech is produced by a cheap, separate translation step (Claude Haiku 4.5 — `Anthropic:TranslationModel`) that translates the stored English text and caches the result **globally** (shared across all users, free to the user — they already paid tokens to unlock the English summary).

- **AI summaries** (`ai_summaries`): English in `Content`, Czech lazily filled into `ContentCs` on the first request by a Czech user. `ISummaryLocalizer` (Application/Ai) resolves the caller's language and returns the right one. It translates **only prose** (summary/highlights/pros/cons) and **never** the enum/code fields (`outlook`/`sentiment` = Bullish/Bearish/Neutral) — those are copied verbatim so the FE can keep keying on them. Wired into both the POST (generate/unlock) and GET (read) paths of the earnings + insider summary handlers.
- **Company descriptions** (`company_profiles`): English in `Description`, Czech lazily filled into `DescriptionCs`. `GET /stocks/{ticker}` returns the single localized `description`.
- **Fail-open**: if translation fails, the English text is returned rather than failing the request.

### Search priority ordering
Stocks matching the query are ordered by:
1. Ticker contains query AND ticker has no `.` (clean symbols like `AAPL`)
2. Name contains query AND ticker has no `.`
3. Ticker contains query AND ticker has `.` (exchange-qualified like `AAPL.L`)
4. Name contains query AND ticker has `.`

---

## Infrastructure / Deployment

**Cloud Run** (managed, us-central1, scale-to-zero)
**Artifact Registry**: `us-central1-docker.pkg.dev/marketpal-dev/{service}/{service}:latest`
**Docker**: always build with `--platform linux/amd64` — the team uses Mac M-series

**Cloud SQL connection from Cloud Run**: Unix socket (not TCP).
Add `--add-cloudsql-instances PROJECT:REGION:INSTANCE` to the deploy command.
Connection string format: `Host=/cloudsql/PROJECT:REGION:INSTANCE;Database=...;Username=...;Password=...`

**Local development**: connect via Cloud SQL public IP — add your IP to authorized networks in Cloud Console.
Local secrets live in `appsettings.Development.json` (gitignored).

**Deploy script**: `./deploy.sh [api|web|both]`
Requires `.env.deploy` (gitignored) — copy from `.env.deploy.example` and fill in values.

**Configuration via env vars** (Cloud Run):
ASP.NET Core maps `__` to `:` in env var names, e.g.:
- `Cors__AllowedOrigins__0` → `Cors:AllowedOrigins[0]`
- `ConnectionStrings__DefaultConnection` → `ConnectionStrings:DefaultConnection`

---

## Known Gotchas

- `Microsoft.AspNetCore.Identity.EntityFrameworkCore` requires `<FrameworkReference Include="Microsoft.AspNetCore.App" />` in `Infrastructure.csproj` when used — without it, MSBuild breaks glob evaluation on Linux. **Do not add ASP.NET Core framework packages to Infrastructure without adding the FrameworkReference.**
- JetBrains Rider on macOS creates `bin\Debug` directories with literal backslashes. These are excluded in `.dockerignore` but will break Docker builds if they slip through.
- FMP bulk profile data has ~15,000+ rows split across multiple parts (part=0, part=1, ...). The import loops until it gets an empty response.
- FMP restates historical financial statements (Income/Balance/CashFlow) without changing the natural key. The bulk import handlers detect this via a per-row SHA-256 `Hash` column — see the "FMP historical restatements" section in `src/MarketPal.Application/CLAUDE.md`. Rows with `Hash IS NULL` (predating the column) lazy-fill on the next import that touches them — `null != newHash` routes the row through the update path, which sets `Hash` and `UpdatedAt`.
- `appsettings.Development.json` is gitignored — new developers need to create it manually.

---

## What Is Not Yet Built

- ASP.NET Core Identity + JWT authentication
- Financials, News, Portfolio, Watchlist domain entities and endpoints
- Scheduled import via Cloud Run Jobs (currently manual trigger)
- Scheduled investors 13F sync (manual admin trigger only for now; sync command exists)
- GitHub Actions CI/CD with Workload Identity Federation
- Local docker-compose for development
- Pagination/filtering on stock list endpoint
- Automated tests (test projects exist but contain only placeholders; team conventions TBD)
- Investors module: all items from `docs/frontend/investors-module.md` have shipped (P2-6 series endpoints exist; FE charts for them are not built yet — deliberately deferred on the FE side)

---

## AI Agents & Skills — Proactive Usage Rules

This project has specialized agents (`.claude/agents/`) and skills (`.claude/skills/`) installed. **You MUST actively use them** — do not wait for the user to ask. The rules below define WHEN each agent/skill activates automatically.

### Core Principle

Before starting ANY task, evaluate which agents and skills apply. Chain them when appropriate. The goal is maximum quality with minimum manual oversight.

---

### Workflow Chains (use these sequences automatically)

**New Feature Development:**
1. `brainstorming` skill — explore requirements, intent, design alternatives BEFORE writing any code
2. `code-architect` agent — design the feature architecture following existing codebase patterns
3. `backend-architect` agent — validate API design, endpoint structure, DTO shape
4. `database-architect` agent — design schema changes, migrations, indexes
5. Implement the feature
6. `code-reviewer` agent + `code-reviewer` skill — review the implementation
7. `test-engineer` agent — generate and validate tests
8. `api-documenter` agent — update API documentation and OpenAPI specs
9. `senior-backend` skill — verify backend patterns, query optimization

**Bug Fix / Debugging:**
1. `error-detective` agent — correlate errors, identify root cause
2. `debugger` agent — diagnose and fix the bug
3. `code-reviewer` agent — review the fix for quality and security
4. `test-engineer` agent — add regression test

**Code Review (when user asks for review or before PR):**
1. `code-reviewer` agent — comprehensive quality review
2. `se-security-reviewer` agent — OWASP Top 10, security patterns
3. `api-security-audit` agent — REST API security, auth vulnerabilities
4. `performance-profiler` agent — identify bottlenecks

**Database Work (schema changes, queries, migrations):**
1. `database-architect` agent — schema design, data modeling
2. `database-optimization` agent — query tuning, indexing strategy
3. `supabase-postgres-best-practices` skill — PostgreSQL optimization rules

**Security Review (before any auth/security feature or on request):**
1. `security-auditor` agent — comprehensive security audit
2. `api-security-best-practices` skill — API auth, validation, rate limiting
3. `vulnerability-scanner` skill — OWASP 2025, supply chain security
4. `sql-injection-testing` skill — SQL injection prevention
5. `broken-authentication` skill — auth/session testing (especially for JWT implementation)

**CI/CD & Deployment:**
1. `deployment-engineer` agent — CI/CD pipeline design
2. `github-actions-expert` agent — secure GitHub Actions workflows with OIDC
3. `cloud-architect` agent — Cloud Run, Cloud SQL architecture decisions
4. `github-workflow-automation` skill — PR automation, issue triage

**Documentation Updates:**
1. `api-documenter` agent — OpenAPI specs, endpoint documentation
2. `technical-writer` agent — API references, developer guides
3. `diagram-architect` agent — architecture diagrams (Mermaid format)
4. `changelog-generator` agent — release notes from git history

**Research & Planning:**
1. `technical-researcher` agent — analyze repos, evaluate libraries, technical decisions
2. `competitive-intelligence-analyst` agent — market analysis, competitor features
3. `planning-with-files` skill — persistent markdown planning for complex tasks

---

### Automatic Trigger Rules

These agents/skills activate **without being asked** when their conditions are met:

| Condition | Auto-activate |
|-----------|---------------|
| Any new feature or significant change | `brainstorming` skill FIRST, then `code-architect` |
| Any code written or modified | `code-reviewer` agent after implementation |
| Any database schema change | `database-architect` + `database-optimization` + `supabase-postgres-best-practices` |
| Any new/modified API endpoint | `api-documenter` agent + `api-security-best-practices` skill |
| Any security-related code (auth, tokens, passwords) | `security-auditor` + `api-security-audit` + `broken-authentication` |
| Any bug report or error investigation | `error-detective` + `debugger` |
| Any CI/CD or deployment change | `deployment-engineer` + `github-actions-expert` |
| Any infrastructure/cloud decision | `cloud-architect` + `monitoring-specialist` |
| Any performance concern | `performance-profiler` + `load-testing-specialist` + `database-optimization` |
| Complex multi-step task | `context-manager` agent + `planning-with-files` skill |
| Commit preparation | `git-commit-helper` skill — semantic conventional commits |
| Code cleanup or refactoring | `technical-debt-manager` agent — assess tech debt impact |
| Production incident or error spike | `devops-troubleshooter` agent — log analysis, debugging |

---

### Documentation Maintenance (MANDATORY)

After every significant change, update relevant documentation:

1. **Root CLAUDE.md** — Keep this file current. When adding new endpoints, schemas, entities, or changing architecture, update the corresponding sections above.
2. **Module CLAUDE.md** — When you change a pattern, convention, or gotcha in any of the modules listed in the "Per-module guidance" table above, update **that module's** CLAUDE.md too. Examples that REQUIRE a module CLAUDE.md update:
   - Adding a new shared utility under `Application/Common/` → update `Application/Common/CLAUDE.md`
   - Changing how the FMP client handles errors / decimals / streaming → update `FinancialModelingPrep/CLAUDE.md`
   - Introducing a new EF pattern (e.g., a different way of handling unique indexes) → update `Persistence/CLAUDE.md`
   - Changing how endpoints handle auth or query params → update `Controllers/CLAUDE.md`
   - Changing the JobRunner switch pattern → update `Worker/CLAUDE.md`
3. **Recipes** — When the standard "how to add X" flow changes, update `docs/recipes/`. The recipes must always reflect the current canonical way to do things.
4. **API Endpoints table** — Add/update rows when endpoints change.
5. **Database schema table** — Update when new schemas/tables are added.
6. **Known Gotchas** — Add new gotchas discovered during development. Project-wide gotchas go in root CLAUDE.md; module-specific ones go in the module's CLAUDE.md.
7. **What Is Not Yet Built** — Remove items as they get implemented, add new planned items.
8. **Changelog** — Use `changelog-generator` agent to generate release notes before each release.
9. **Architecture diagrams** — Use `diagram-architect` agent to create/update Mermaid diagrams when architecture changes.

---

### Agent Reference (quick lookup)

**Development:** `code-reviewer`, `backend-architect`, `debugger`, `context-manager`, `test-engineer`, `error-detective`, `code-architect`, `code-explorer`
**Database:** `database-architect`, `database-optimization`
**Security:** `security-auditor`, `api-security-audit`, `github-actions-expert`, `se-security-reviewer`
**Documentation:** `api-documenter`, `technical-writer`, `changelog-generator`, `diagram-architect`
**DevOps:** `deployment-engineer`, `cloud-architect`, `devops-troubleshooter`, `monitoring-specialist`
**Research:** `technical-researcher`, `competitive-intelligence-analyst`, `performance-profiler`, `load-testing-specialist`, `technical-debt-manager`

### Skill Reference (quick lookup)

**Development:** `senior-architect`, `senior-backend`, `webapp-testing`, `code-reviewer`, `git-commit-helper`, `brainstorming`
**Security:** `api-security-best-practices`, `vulnerability-scanner`, `sql-injection-testing`, `broken-authentication`, `security-best-practices`
**Database:** `supabase-postgres-best-practices`
**Workflow:** `planning-with-files`, `github-workflow-automation`
