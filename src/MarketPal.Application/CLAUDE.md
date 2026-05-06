# Application Layer

Use cases, business orchestration, and the contracts that Infrastructure implements. **Never** references EF Core, HttpClient, or any infrastructure concern.

## Folder layout

```
Application/
  {Feature}/                      # one folder per feature (Financials, Watchlist, Auth, ...)
    Commands/{OperationName}/
      {OperationName}Command.cs   # public record + Result record
      {OperationName}Handler.cs
    Queries/{OperationName}/
      {OperationName}Query.cs
      {OperationName}Handler.cs
    Dtos/                         # feature-scoped DTOs returned by handlers
  Common/
    Interfaces/                   # repo + external client interfaces (I*)
    Models/                       # cross-cutting DTOs and request models
    Models/FmpClient/             # FMP DTOs returned by the client
    {SharedUtility}.cs            # see Common/CLAUDE.md
```

## Conventions

### Commands & queries
- Each operation = one `record` implementing `IRequest<TResult>` (or `IRequest` for fire-and-forget).
- File naming: `{OperationName}Command.cs` / `{OperationName}Query.cs`.
- The result record lives in **the same file** as the request record. Don't split.
- Result records use named flags (e.g., `bool StockFound`, `bool ValidPeriod`) — never throw for "not found" or validation failures; let the controller translate flags to HTTP codes.

```csharp
public record GetIncomeStatementsQuery(string Ticker, int Limit, string Period, string[]? Properties = null)
    : IRequest<GetIncomeStatementsResult>;

public record GetIncomeStatementsResult(bool StockFound, bool ValidPeriod, List<IncomeStatementDto> Data);
```

For multi-outcome commands, prefer an `enum` over multiple booleans:

```csharp
public enum CreateWatchlistOutcome { Created, InvalidName, DuplicateName }
public record CreateWatchlistResult(CreateWatchlistOutcome Outcome, Guid? WatchlistId);
```

### Handlers
- Use **primary constructor injection** — no separate field declarations:
  ```csharp
  public class GetFooHandler(IFooRepository repo, IBarService bar)
      : IRequestHandler<GetFooQuery, GetFooResult>
  ```
- Keep them thin — orchestrate, don't implement. Move heavy logic to `Common/` helpers (e.g., `YoyGrowthCalculator`, `PropertyFilter`).
- Validate cheap things at the top, fast-fail on result records.

### DTOs
- Feature-scoped DTOs in `{Feature}/Dtos/`. Cross-cutting / FMP DTOs in `Common/Models/`.
- DTOs are `record` types with positional parameters.
- Numeric fields on chart-style endpoints should be `decimal?` (so `PropertyFilter` can null them out for filtering — see `Common/CLAUDE.md`).
- Metadata fields (`Date`, `Period`, `FiscalYear`, `ReportedCurrency`) stay non-nullable.
- Never expose domain entities directly; always map entity → DTO inside the handler's `.Select(...)`.

### Repository interfaces
- Live in `Common/Interfaces/`, named `I{Entity}Repository`.
- Inherit from `IRepository<TEntity>` (in same folder) for shared CRUD signatures.
- Add `Remove(TEntity)` per-repo when needed — `IRepository<T>` does NOT include it.
- Methods follow these naming rules:
  - `GetByXxxAsync` → returns entities
  - `GetXxxIdsAsync`, `GetXxxKeysAsync` → returns projected lightweight values (use these on hot paths to avoid EF change-tracker overhead)
  - `ExistsByXxxAsync` → returns `bool`
  - `CountByXxxAsync` → returns `int`

## Gotchas

### Memory pressure on bulk imports
The bulk import handlers (Financials, KeyMetrics, Ratios, etc.) historically OOM'd on Cloud Run. The pattern that made them stable:

1. Use **lightweight projection** when you only need ticker→Id maps:
   ```csharp
   var tickerIdMap = await stockRepo.GetTickerIdMapAsync(tickers, ct);  // string→Guid, AsNoTracking
   ```
2. Use **composite-key existence checks** instead of loading full entities:
   ```csharp
   var existingKeys = await repo.GetExistingKeysAsync(stockIds, year, periods, ct);  // HashSet<(Guid, int, string)>
   ```
3. **Batch + `ClearChangeTracker()`** after each save:
   ```csharp
   const int batchSize = 2000;
   for (var i = 0; i < toInsert.Count; i += batchSize) {
       repo.AddRange(batch);
       await repo.SaveChangesAsync(ct);
       repo.ClearChangeTracker();  // critical — prevents tracker accumulation
   }
   ```

If you write a bulk handler that doesn't follow this pattern, it WILL OOM. See `Persistence/CLAUDE.md` for the repo-side responsibilities.

### Detecting FMP historical restatements
The financial statement bulk handlers (Income/Balance/CashFlow) cannot rely on a "key exists → skip" check, because FMP retroactively restates historical filings. The pattern is:

1. Compute `FinancialStatementHasher.Compute(fmpDto)` for every incoming row (see `Common/CLAUDE.md`).
2. Project `(Id, CreatedAt, Hash)` alongside the existence key from the repo: `GetExistingKeysWithHashAsync(...)` returns `Dictionary<(StockId, FiscalYear, Period), (Guid Id, DateTime CreatedAt, string? Hash)>`.
3. Three branches per row:
   - Key absent → insert (with computed `Hash`).
   - Key present, `Hash` matches → skip (`unchanged++`).
   - Key present, `Hash` mismatch (or null on a pre-backfill row) → build a fresh entity, copy `Id` and `CreatedAt` from the existing row, set `UpdatedAt = UtcNow`, set new `Hash`, and add to `toUpdate`. EF's full-row UPDATE preserves `CreatedAt` because the stub carries the original.
4. Save inserts and updates in separate batched passes — `AddRange` then `UpdateRange`, each followed by `SaveChanges` + `ClearChangeTracker`.

Don't attempt this without the `Hash` column — full-row equality checks would require loading every existing entity, which OOMs at this scale.

### Lazy-fill for rows that predate the Hash column
Rows persisted before the `Hash` column was added have `Hash IS NULL`. The import flow handles this naturally: `null != newHash` is true, so the row goes down the update path, which writes the new field values + computed `Hash` + `UpdatedAt`. Each null-hash row pays a single full-row UPDATE the first time FMP returns it again; subsequent imports skip cleanly.

### Result records vs exceptions
Don't throw `KeyNotFoundException` etc. for "not found" or "invalid input" cases. Use a flag on the result record. The controller maps the flag to the HTTP code.

```csharp
// ✗ BAD
throw new KeyNotFoundException("Stock not found");

// ✓ GOOD
return new GetFooResult(StockFound: false, Data: []);
```

Reserve exceptions for genuine "this should never happen" cases (database errors, malformed config, etc.).

### MediatR scope usage in Worker
The Worker's JobRunner uses **scope-per-handler** (`SendInNewScope<T>`) to dispose the EF DbContext between commands within a single job. Don't bypass this when adding new jobs — see `Worker/CLAUDE.md`.

## Standards reminders

- Never reference `Microsoft.EntityFrameworkCore.*` here.
- Never reference `System.Net.Http.*` here.
- DTOs go in `{Feature}/Dtos/` or `Common/Models/`, never in handler files.
- Don't introduce a new shared helper without checking `Common/CLAUDE.md` for existing ones — there's likely one already.
