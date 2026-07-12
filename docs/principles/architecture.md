# Architecture Principles

Layer boundaries, CQRS shape, controller/auth rules, and DI wiring for the MarketPal API.
Applies to: coding agent + reviewer + humans

Source docs (do not duplicate — link):
[root CLAUDE.md](../../CLAUDE.md) ·
[Controllers/CLAUDE.md](../../src/MarketPal.Api/Controllers/CLAUDE.md) ·
[Application/CLAUDE.md](../../src/MarketPal.Application/CLAUDE.md) ·
[Common/CLAUDE.md](../../src/MarketPal.Application/Common/CLAUDE.md) ·
[Persistence/CLAUDE.md](../../src/MarketPal.Infrastructure/Persistence/CLAUDE.md)
Recipes: [add-endpoint](../recipes/add-endpoint.md) · [add-entity](../recipes/add-entity.md) · [add-fmp-method](../recipes/add-fmp-method.md)
Siblings: [database](database.md) · [fmp-integration](fmp-integration.md) · [data-parsing](data-parsing.md) · [shared-utilities](shared-utilities.md) · [testing](testing.md) · [code-review](code-review.md) · [feature-workflow](feature-workflow.md)

---

## 1. Layer dependency rule

Dependency direction is one-way: `Api → Infrastructure → Application → Domain`.

| Layer | MUST | NEVER |
|---|---|---|
| `MarketPal.Domain` | Plain entities inheriting `BaseEntity` (Id/CreatedAt/UpdatedAt), grouped by schema folder | Reference ANY other project or NuGet package |
| `MarketPal.Application` | Use cases, MediatR handlers, `I*` interfaces, DTOs | `using Microsoft.EntityFrameworkCore.*`; `using System.Net.Http.*`; reference `Infrastructure` |
| `MarketPal.Infrastructure` | Implement Application `I*` interfaces; own EF Core, `HttpClient`, external clients | Contain business/orchestration logic (that's the handler's job) |
| `MarketPal.Api` | Thin HTTP→MediatR translation only | Contain business logic; talk to repos/`DbContext`/FMP directly |

**How to spot a violation (reviewer checklist):**
- `grep -rn "EntityFrameworkCore\|System.Net.Http\|HttpClient\|DbContext" src/MarketPal.Application/` → any hit is a violation.
- A controller that injects anything other than `ISender` (see every controller: `Controller(ISender sender)`), or that news up a repository / calls FMP / reads `DbContext` → violation. Controllers dispatch via `sender.Send(...)` and nothing else.
- A handler that references a concrete Infrastructure type instead of an `I*` interface → violation.
- Business rules living in a controller (existence checks, uniqueness, ownership) → move to the handler (§3, §4).

Both rules are also asserted in [Application/CLAUDE.md](../../src/MarketPal.Application/CLAUDE.md) "Standards reminders". This file is the enforceable summary.

---

## 2. CQRS shape

One operation = one `record` implementing `IRequest<TResult>` (or `IRequest` for fire-and-forget imports).

**MUST:**
- Put the request record AND its result record **in the same file** — `{Operation}Command.cs` / `{Operation}Query.cs`. Do NOT split into two files. See `CreateWatchlistCommand.cs`:
  ```csharp
  public record CreateWatchlistCommand(Guid UserId, string Name) : IRequest<CreateWatchlistResult>;
  public enum CreateWatchlistOutcome { Created, InvalidName, DuplicateName }
  public record CreateWatchlistResult(CreateWatchlistOutcome Outcome, Guid? WatchlistId);
  ```
- Handler in the **same folder**, **primary-constructor injection**, no field declarations. See `CreateWatchlistHandler`:
  ```csharp
  public class CreateWatchlistHandler(IWatchlistRepository watchlistRepository)
      : IRequestHandler<CreateWatchlistCommand, CreateWatchlistResult>
  ```
- Keep handlers thin: orchestrate, fast-fail on result records, push heavy logic to `Common/` helpers ([Common/CLAUDE.md](../../src/MarketPal.Application/Common/CLAUDE.md)).
- Map entity → DTO inside the handler; never return domain entities from a handler.

**Result flags/enums, NOT exceptions**, for "not found" / validation / conflict:
- **2 outcomes** → a named `bool` flag. `GetIncomeStatementsResult(bool StockFound, bool ValidPeriod, List<…> Data)`; `DeleteWatchlistResult.Deleted`; `GetStockByTickerQuery` returns a **nullable DTO** (`null` = not found — see `StocksController.GetByTicker`).
- **3+ outcomes** (success/invalid/conflict/…) → an `enum` outcome, so the controller `switch` is exhaustive. `CreateWatchlistOutcome`, `RenameWatchlistOutcome`, `UpdateWatchlistStockOutcome`, `GetOrGenerateEarningsSummaryOutcome`.

**NEVER** `throw new KeyNotFoundException`/argument exceptions for not-found or bad input. Reserve exceptions for genuine "should never happen" (DB failure, malformed config). See [Application/CLAUDE.md](../../src/MarketPal.Application/CLAUDE.md) "Result records vs exceptions".

---

## 3. Decision: new controller vs extend; new feature folder

### New controller vs extend an existing one — decide by TOP-LEVEL route/domain

```
Is there already a controller whose [Route] owns this top-level segment?
├─ YES → add the endpoint there.
└─ NO  → new controller (one per top-level domain).
```

Controller ↔ route ownership (authoritative table in [Controllers/CLAUDE.md](../../src/MarketPal.Api/Controllers/CLAUDE.md)):

| Route root | Controller |
|---|---|
| `/stocks`, `/stocks/{ticker}/notable-investors`, `/stocks/{ticker}/investors` | `StocksController` |
| `/stocks/{ticker}/…`, `/financials/…` (batch), `/earnings-calendar` (income/balance/cashflow/ratios/ttm) | `FinancialsController` |
| `/investors` | `InvestorsController` |
| `/watchlist` | `WatchlistController` |
| `/portfolio` | `PortfolioController` |
| `/dashboard` | `DashboardController` |
| `/ai` | `AiSummariesController` |
| `/notable-investors` | `NotableInvestorsController` |
| `/auth` | `AuthController` |
| `/admin/import` (FMP import triggers) | `AdminImportController` |
| `/admin/notable-investors` (non-import notable admin ops) | `AdminNotableController` |

- Admin note: FMP-import triggers go in `AdminImportController`; other notable-domain admin ops go in `AdminNotableController`. Keep that split.
- Inline request DTOs (`record`) at the **bottom of the controller file** when only that controller uses them (see `PortfolioTickersRequest`, `WatchlistNameRequest`). Response models that mirror a result also go here (`CreateWatchlistResponse`).

### New Application feature folder

Add a new `Application/{Feature}/` folder when the operation belongs to a distinct use-case domain (e.g. `Watchlist`, `Portfolio`, `Financials`, `Ai`, `Dashboard`, `DataImport`). Within it: `Commands/{Op}/`, `Queries/{Op}/`, `Dtos/`. Cross-cutting DTOs and shared helpers go in `Common/`, never in a feature folder. Layout in [Application/CLAUDE.md](../../src/MarketPal.Application/CLAUDE.md).

---

## 4. Authorization: `[Authorize]` + `TryGetUserId`

**Defaults:**
- User-facing controllers: class-level `[Authorize]` (JWT). See `StocksController`, `WatchlistController`, `PortfolioController`, `AiSummariesController`, `DashboardController`.
- Admin controllers: class-level `[ApiKeyAuth]` (validates the `X-Api-Key` header against config `AdminApiKey` — see `src/MarketPal.Api/Filters/ApiKeyAuthAttribute.cs`). See `AdminImportController`.
- `[AllowAnonymous]` only for genuinely public endpoints (rare); `/health` uses it in `Program.cs`.

**Getting the user id — MUST use the local helper, never read claims inline elsewhere:**
```csharp
if (!TryGetUserId(out var userId)) return Unauthorized();
// userId is Guid

private bool TryGetUserId(out Guid userId)
{
    var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
    return Guid.TryParse(claim, out userId);
}
```
Copy this helper verbatim from `WatchlistController`. `userId` flows into the command/query — handlers scope by it and enforce ownership.

**HARD RULE — auth toggles NEVER get committed:**
- NEVER commit a commented-out `[Authorize]` / `[ApiKeyAuth]` toggle. `FinancialsController`'s `[Authorize]` is sometimes commented out locally for FE testing — restore the real attribute before committing (see [Controllers/CLAUDE.md](../../src/MarketPal.Api/Controllers/CLAUDE.md) "`[Authorize]` toggle for local testing").
- A reviewer MUST block any diff that adds or preserves a commented-out auth attribute.
- Reviewer grep: `grep -rn "//\s*\[Authorize\]\|//\s*\[ApiKeyAuth\]" src/MarketPal.Api/Controllers/` → must return nothing.

**Ownership → 404, not 403:** for owner-scoped resources (watchlists, portfolio, summaries), a non-owner gets `404 Not Found`, never `403`, so existence isn't leaked. Handlers return the not-found flag when `userId` doesn't match. See [Controllers/CLAUDE.md](../../src/MarketPal.Api/Controllers/CLAUDE.md) "Don't leak existence info".

---

## 5. Result-flag → HTTP status mapping

Controllers translate flags/enums to status codes and nothing more. Canonical mapping:

| Result signal | HTTP | Body |
|---|---|---|
| `StockFound: false` / nullable DTO is `null` / generic not-found | `404` | (none) |
| `ValidPeriod: false` / generic input validation | `400` | error string |
| `Outcome: InvalidName` / `InvalidInput` | `400` | error string |
| `Outcome: DuplicateName` (uniqueness conflict) | `409` | error string |
| `Outcome: InsufficientTokens` (billing) | `402` | `{ balance, required }` |
| Created (POST) | `201` | `new { id }` / response record |
| Renamed / Deleted / Updated (PATCH/PUT/DELETE) | `204` | (none) |
| Read / list success | `200` | `result.Data` (or the DTO) |
| Unmatched enum arm (`_`) | `500` | (none) |

**Shapes:**
- Two-flag read (`FinancialsController.GetIncomeStatements`):
  ```csharp
  if (!result.StockFound) return NotFound();
  if (!result.ValidPeriod) return BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, FY, or quarter.");
  return Ok(result.Data);
  ```
- Multi-outcome `switch` — MUST end with `_ => StatusCode(500)` (`WatchlistController.Create`, `AiSummariesController.GenerateEarningsSummary`):
  ```csharp
  return result.Outcome switch
  {
      CreateWatchlistOutcome.Created       => Created(string.Empty, new CreateWatchlistResponse(result.WatchlistId)),
      CreateWatchlistOutcome.InvalidName   => BadRequest("Name is required and must be 1-50 characters."),
      CreateWatchlistOutcome.DuplicateName => Conflict("You already have a watchlist with this name."),
      _ => StatusCode(500)
  };
  ```

**Validation placement:** cheap format checks (e.g. `period is not ("FY" or "quarter")`) MAY sit in the controller as an early exit OR in the handler — match what the handler already does; if the check repeats across 2+ endpoints, push it into the handler. Existence, uniqueness, and ownership checks ALWAYS live in the handler. See [Controllers/CLAUDE.md](../../src/MarketPal.Api/Controllers/CLAUDE.md) "Where to put the validation".

Every action SHOULD declare its `[ProducesResponseType(...)]` set (frontend generates models from the OpenAPI/Scalar spec). Don't hand-validate malformed query params — ASP.NET returns `400` on bind failure before the handler runs.

---

## 6. DI registration for a new repo / handler / service

MediatR handlers are auto-discovered — **no manual registration**. `AddApplication()` scans the assembly:
`cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly)` in `src/MarketPal.Application/DependencyInjection.cs`. A new command/query + handler needs zero DI changes.

Register explicitly in `src/MarketPal.Infrastructure/DependencyInjection.cs` (`AddInfrastructure`):

| Adding | Line to add | Lifetime |
|---|---|---|
| New repository | `services.AddScoped<IFooRepository, FooRepository>();` | Scoped (per-request; shares the `AppDbContext`) |
| New external HTTP client | `services.AddHttpClient<IFooClient, FooClient>(c => c.BaseAddress = new Uri(configuration["foo:BaseUrl"] ?? "…"));` | via `AddHttpClient` (see `IFmpClient`/`IDiscordAuthService`) |
| Stateless service (hashing, JWT, translation) | `services.AddSingleton<IFooService, FooService>();` | Singleton (see `IJwtService`, `IPasswordHasher`, `ITranslationService`) |
| Options bound to config | `services.Configure<FooOptions>(configuration.GetSection(FooOptions.SectionName));` | (see `StripeOptions`) |

Application-layer stateful helpers (resolvers, localizers) register in `AddApplication()` as `Scoped` — see `IDashboardSourceResolver`, `ISummaryLocalizer`, `SymbolChangeResolver`.

**Rules:**
- Repositories are **always `Scoped`** — a `Singleton` repo would capture the scoped `DbContext` and corrupt state across requests.
- Register against the **`I*` interface**, never the concrete type (preserves the layer boundary from §1).
- New repo steps end-to-end: interface in `Application/Common/Interfaces/I{Entity}Repository.cs` → impl in `Infrastructure/Persistence/Repositories/…` → one `AddScoped` line here. Full walkthrough: [add-entity](../recipes/add-entity.md), [add-endpoint](../recipes/add-endpoint.md).

---

## Quick reference (agent + reviewer)

- [ ] Application has zero `EntityFrameworkCore` / `HttpClient` references.
- [ ] Controller injects only `ISender`; body is dispatch + flag→status mapping.
- [ ] Command/Query record + Result record in the **same file**; handler uses a primary constructor.
- [ ] Not-found / invalid / conflict returned as flags/enums, never thrown.
- [ ] `switch` on an outcome enum ends with `_ => StatusCode(500)`.
- [ ] User id obtained via `TryGetUserId`; owner-scoped misses return `404`.
- [ ] No commented-out `[Authorize]`/`[ApiKeyAuth]` anywhere in the diff.
- [ ] New repo registered `AddScoped` against its interface in `Infrastructure/DependencyInjection.cs`; new handler needs no DI.

**Commits:** single-line, present-tense, no body noise — `Feature add - …`, `Refactor - …`, `Docs - …`. NEVER add a Claude signature or `Co-Authored-By` line.
