# Persistence (EF Core + PostgreSQL)

EF Core access to Cloud SQL Postgres. All entity configurations and migrations live here.

## Folder layout

```
Persistence/
  AppDbContext.cs                    # all DbSets registered, schema-per-domain
  Configurations/
    {SchemaName}/                    # market, financials, news, watchlist, auth
      {Entity}Configuration.cs
  Migrations/                        # EF-generated migrations
  Repositories/
    RepositoryBase.cs                # generic CRUD shared by all repos
    {Entity}Repository.cs            # implements I{Entity}Repository
```

## DbContext setup

`AppDbContext` declares one `DbSet<T>` per entity grouped by schema (visual structure only — schema is set per entity config). New entity → add a new `DbSet<T>` in the right section.

Configurations are auto-discovered via `modelBuilder.ApplyConfigurationsFromAssembly(...)` — you never have to wire them up by hand.

## Entity configurations

Every entity gets a `{Entity}Configuration : IEntityTypeConfiguration<T>` in `Configurations/{Schema}/`.

### Required calls
```csharp
public void Configure(EntityTypeBuilder<Foo> builder)
{
    builder.ToTable("foos", "schema_name");                 // ALWAYS set schema
    builder.HasKey(e => e.Id);

    // Strings: HasMaxLength + IsRequired (or not)
    builder.Property(e => e.Name).IsRequired().HasMaxLength(50);

    // Decimals: ALWAYS HasPrecision (matches FmpClient Clamp args)
    builder.Property(e => e.Price).HasPrecision(18, 4);

    // Indexes & relationships ↓
}
```

**If you forget `HasPrecision`** the migration will use the Postgres default (`numeric(18,2)`), which silently rounds and may overflow. Don't.

### Decimal precision conventions
Match these to the FMP `Clamp(...)` calls in `FmpClient.cs`:
| Use case | Precision/scale |
|---|---|
| Absolute money (large) | `(24, 2)` |
| Ratios / percentages | `(18, 6)` |
| Per-share / Graham / price | `(18, 4)` |
| Securities counts (shares) | `(18, 4)` |

### Unique indexes
- Use composite unique indexes for natural keys. Example: `(StockId, FiscalYear, Period)`.
- For data that legitimately appears under multiple stocks (cross-listed companies' insider trades), **include `StockId`** in the composite key — otherwise GOOGL and GOOG conflict on the same SEC filing.
- Always declare unique indexes via `builder.HasIndex(e => new { ... }).IsUnique()`.

### Relationships
- Specify `OnDelete(DeleteBehavior.Cascade)` deliberately. Most child rows should cascade with their parent (e.g., delete a Watchlist → delete its WatchlistStock rows).
- For shared parent tables (e.g., `Stock` referenced by many child entities), the FK from each child cascades from the stock side.

## Repositories

Each entity gets `{Entity}Repository : RepositoryBase<TEntity>, I{Entity}Repository`. The base provides `GetByIdAsync`, `Add`, `AddRange`, `Update`, `UpdateRange`, `SaveChangesAsync`, `ClearChangeTracker`. **Not** `Remove` — add it on the specific repo when needed.

### Read patterns
- **Read-only queries**: always `.AsNoTracking()`. Cuts memory.
- **Lightweight projections**: when the handler only needs a few fields (e.g., `(StockId, Period, FiscalYear)` for existence checks), project to an anonymous type then materialize a `HashSet`/`Dictionary`. Returning full entities for an existence check is the #1 cause of OOM.
  ```csharp
  public async Task<HashSet<(Guid, int, string)>> GetExistingKeysAsync(...)
  {
      var keys = await _context.Foos
          .AsNoTracking()
          .Where(...)
          .Select(f => new { f.StockId, f.FiscalYear, f.Period })
          .ToListAsync(ct);
      return keys.Select(k => (k.StockId, k.FiscalYear, k.Period)).ToHashSet();
  }
  ```
- **Ticker → Id maps**: prefer `IStockRepository.GetTickerIdMapAsync(...)` over `GetByTickersAsync(...)` when you only need the IDs. Returns `Dictionary<string, Guid>` directly.

### Bulk inserts (worker / admin imports)
The pattern that survives Cloud Run's memory limits:
1. Build the `toInsert` list (entities are small; this is fine).
2. Loop in chunks of `2000`:
   ```csharp
   const int batchSize = 2000;
   for (var i = 0; i < toInsert.Count; i += batchSize) {
       var batch = toInsert.Skip(i).Take(batchSize).ToList();
       repo.AddRange(batch);
       await repo.SaveChangesAsync(ct);
       repo.ClearChangeTracker();    // ← critical: prevents tracker from holding all batches
       _logger.LogInformation(...);
   }
   ```
3. If you skip `ClearChangeTracker()` you'll OOM after a few batches because EF keeps every saved entity in the tracker.

### Bulk deletes
Use `ExecuteDeleteAsync(...)` (EF 7+) — it's a single SQL `DELETE ... WHERE ...` and bypasses change tracking entirely. Example: `RemoveWatchlistStocksAsync`.

### Bulk updates that restate existing rows (FMP financial statements)
When a row may need to be **replaced in place** (FMP restates historical filings), the handler builds a stub entity and calls `UpdateRange(...)`. EF generates a full-row `UPDATE`, so the stub MUST carry the original `Id` AND `CreatedAt` — otherwise `CreatedAt` gets clobbered to `default(DateTime)`.

The repository projection that supports this returns `Dictionary<(StockId, FiscalYear, Period), (Guid Id, DateTime CreatedAt, string? Hash)>`:
```csharp
var rows = await _context.BalanceSheets
    .AsNoTracking()
    .Where(b => stockIds.Contains(b.StockId) && b.FiscalYear == year && periods.Contains(b.Period))
    .Select(b => new { b.Id, b.StockId, b.FiscalYear, b.Period, b.CreatedAt, b.Hash })
    .ToListAsync(ct);
```
See `IBalanceSheetRepository.GetExistingKeysWithHashAsync` and the `Application/CLAUDE.md` "FMP historical restatements" section for the handler-side flow.


## Migrations

Run from solution root:
```bash
dotnet ef migrations add MigrationName \
  --project src/MarketPal.Infrastructure \
  --startup-project src/MarketPal.Api
```

Apply locally:
```bash
dotnet ef database update \
  --project src/MarketPal.Infrastructure \
  --startup-project src/MarketPal.Api
```

**Migrations are applied manually** — nothing in `Program.cs` calls `Migrate()`. Run `dotnet ef database update` (against the target DB's connection string) yourself, *before* deploying code that depends on the new schema. Additive changes (nullable columns): DB first, then deploy. Destructive changes (dropping tables): make sure the deployed code no longer touches them first.

### Migration discipline
- One migration per logical change. Don't bundle unrelated schema edits.
- Migration name = "verb + thing", PascalCase. E.g., `AddWatchlists`, `InsiderTradesAddStockIdToUniqueIndex`.
- Review the generated `.cs` migration file before committing — EF sometimes generates surprising things (column reorders, default value rewrites).
- Never edit a migration that's already been applied to production. Add a new one instead.

## Connection / runtime config

- Connection string: `ConnectionStrings__DefaultConnection` env var.
- Cloud Run uses Unix socket: `Host=/cloudsql/PROJECT:REGION:INSTANCE;Database=...`.
- Local dev uses Cloud SQL public IP (your IP whitelisted).
- DbContext is **scoped** in DI (default for ASP.NET Core). Do not register as singleton — EF DbContext is not thread-safe.

## Gotchas

### DateTime kind matters in queries
Postgres `timestamptz` returns `Kind=Utc`. `DateTime.Parse(...)` returns `Kind=Unspecified`. They don't compare equal in `HashSet<(..., DateTime, ...)>`. Always normalize FMP-parsed dates with `DateTime.SpecifyKind(d, DateTimeKind.Utc)` **before** comparing them against DB results.

### Init-only setters via reflection
Records compile to init-only setters. Reflection's `PropertyInfo.SetValue(...)` works on them at runtime — used by `PropertyFilter` (see `Application/Common/CLAUDE.md`). No EF concern, but worth knowing.

### Forgetting to add a DbSet
A new entity won't bind until `AppDbContext` has a `DbSet<TEntity>` for it. The migration `add` command will warn but the missing DbSet is easy to overlook.

### Test environments and the `auth` schema
The `auth` schema holds Identity tables. Migrations touching it require `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, which transitively pulls in ASP.NET Core packages. The Infrastructure project deliberately uses `<FrameworkReference Include="Microsoft.AspNetCore.App" />` to make this work — don't remove it.

### Composite unique index column order
Postgres uses the leading column for filtering. Put the most-selective column first. E.g., for insider trades: `(StockId, Url, ...)` — `StockId` is more selective than `Url`.

## Recipe

To add a new entity end-to-end (domain → config → migration → repo), see `docs/recipes/add-entity.md`.
