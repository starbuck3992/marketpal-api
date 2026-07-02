# Data Parsing & Safe Persistence

Rules for parsing external (FMP) data and writing it to Postgres without corrupting values, mismatching rows, or OOM-ing Cloud Run.
Applies to: coding agent + reviewer + humans

Ground for every rule below lives in real code:
- [`FmpClient.cs`](../../src/MarketPal.Infrastructure/ExternalApis/FinancialModelingPrep/FmpClient.cs) — parsing, `ParseDecimal`, `Clamp`, `ClampToPrecision`, `CreateCsvConfig`
- [`FinancialStatementHasher.cs`](../../src/MarketPal.Application/Common/FinancialStatementHasher.cs) — restatement hashing
- [`ImportBulkIncomeStatementsHandler.cs`](../../src/MarketPal.Application/DataImport/Commands/ImportBulkIncomeStatements/ImportBulkIncomeStatementsHandler.cs) — the canonical three-branch bulk flow
- [`DashboardReadRepository.cs`](../../src/MarketPal.Infrastructure/Persistence/Repositories/DashboardReadRepository.cs) — `INSERT ... ON CONFLICT DO NOTHING`

Do not restate the prose here. This file is the decision list. Deep dives:
[fmp-integration](./fmp-integration.md) · [database](./database.md) · [architecture](./architecture.md) · [testing](./testing.md) · [shared-utilities](./shared-utilities.md) · [code-review](./code-review.md) · [feature-workflow](./feature-workflow.md).
Source docs: [FMP CLAUDE.md](../../src/MarketPal.Infrastructure/ExternalApis/FinancialModelingPrep/CLAUDE.md) · [Persistence CLAUDE.md](../../src/MarketPal.Infrastructure/Persistence/CLAUDE.md) · [Application CLAUDE.md](../../src/MarketPal.Application/CLAUDE.md).

---

## 1. DateTime.Kind — the silent HashSet mismatch

FMP-parsed `DateTime` is `Kind=Unspecified` (`DateTime.TryParse` / `DateTime.Parse`). Postgres `timestamptz` reads back `Kind=Utc`. **Two values for the same instant are NOT equal in a `HashSet`/`Dictionary` key** if their `Kind` differs.

- MUST wrap every FMP-parsed `DateTime` in `DateTime.SpecifyKind(d, DateTimeKind.Utc)` **before** it is (a) stored on an entity, or (b) put into a dedup/existence comparison key.
- This applies to `DateTime` (`timestamptz`) only. `DateOnly` fields (`Date`, `FilingDate` on statements) carry no `Kind` — leave them alone.
- The normalization happens **handler-side**, not in `FmpClient` — the client returns raw `Unspecified` values (see `AcceptedDate: DateTime.TryParse(...)` in `FmpClient.cs`).

Real examples to copy: `ImportBulkIncomeStatementsHandler.CreateEntity` (`AcceptedDate = DateTime.SpecifyKind(data.AcceptedDate, DateTimeKind.Utc)`), and the dedup key in `GetInsiderTradesHandler` (`.DistinctBy(i => (i.Url, ..., DateTime.SpecifyKind(i.TransactionDate, DateTimeKind.Utc), ...))`).

Reviewer check:
```
new DateTime field from FMP being stored or keyed?
  └─ is it SpecifyKind(..., Utc)?  no → BLOCK
```

> Note: `FinancialStatementHasher` deliberately ignores `Kind` (formats components only), so a hash computed on the `Unspecified` DTO matches the `Utc` entity. That is the hasher's job — it does NOT excuse you from `SpecifyKind` on the stored value.

---

## 2. Decimals — always clamp, never trust the default

**NEVER let a decimal reach an EF column without going through a clamp.** Missing `HasPrecision` on the config falls back to Postgres `numeric(18,2)`, which silently rounds and overflows.

Two entry points (both in `FmpClient.cs`):
- CSV / string path → `ParseDecimal(value, precision, scale)`
- JSON `decimal?` path → `Clamp(value, precision, scale)` (returns `0m` on null) or `ClampNullable(value, precision, scale)` (preserves `null` for genuinely-optional fields)

Both funnel into `ClampToPrecision` → `Math.Round(value, scale, MidpointRounding.AwayFromZero)` then ±max clamp.

**Precision/scale — the clamp args MUST equal the entity's `HasPrecision(...)`.** The canonical precision/scale table is [database.md §4](./database.md) — do not restate it here (triplicating it is exactly how `Eps` once drifted to `18,4`; it is `18,6`).

Rules:
- MUST pass explicit `(precision, scale)` — do not rely on the `ParseDecimal`/`Clamp` defaults (`24, 2`) for anything that isn't large money. See the per-field args in `ImportBulkIncomeStatementsHandler` (e.g. `Eps` → `18, 6`, `WeightedAverageShsOut` → `24, 0`).
- When you add a decimal field, set clamp args in `FmpClient` AND `HasPrecision` in the config in the **same change**. Mismatch = overflow at write time.
- Use `ClampNullable` (not `Clamp`) for FMP premium-gated / sparse fields so `null` survives instead of collapsing to `0m`.

See [database](./database.md) for the config-side rule and [fmp-integration](./fmp-integration.md) for the parse-side rule.

---

## 3. Scientific notation & garbage input

FMP CSV emits scientific notation (`4.44e-16`) and junk (`"infinity"`, empty cells).

- MUST parse decimals with `NumberStyles.Float` + `CultureInfo.InvariantCulture` — this is what `ParseDecimal` does. Plain `decimal.Parse` without `NumberStyles.Float` throws on `e`-notation.
- `ParseDecimal` already handles: `"infinity"` → `0m`, empty/whitespace → `0m`, any parse throw → `0m` (fail-soft). Route all string→decimal through it; do not hand-roll `decimal.Parse`.
- CSV config is fixed in `CreateCsvConfig()`: `PrepareHeaderForMatch = lower`, and `MissingFieldFound / HeaderValidated / BadDataFound = null` (non-strict). Reuse it for every CSV endpoint; do not construct a bespoke `CsvConfiguration`.

---

## 4. Restatement detection (Income / Balance / CashFlow only)

FMP retroactively **restates historical filings without changing the natural key** `(StockId, FiscalYear, Period)`. A "key exists → skip" check would miss the update. A "load rows, compare all fields" check would OOM.

**When required:** any import of a statement type FMP restates — currently Income, Balance, CashFlow. NOT required for append-only data (insider trades, news, press releases) — those use a plain existence-key skip.

**The pattern (mirror `ImportBulkIncomeStatementsHandler` exactly):**
1. `var newHash = FinancialStatementHasher.Compute(fmpDto);` for every incoming row. Pass the **FMP DTO** (or the entity — same value hashes identically by design).
2. Fetch existing keys **with hash**: `repo.GetExistingKeysWithHashAsync(stockIds, year, dbPeriods, ct)` → `Dictionary<(StockId, FiscalYear, Period), (Guid Id, DateTime CreatedAt, string? Hash)>`.
3. Three branches per row:

```
key absent                     → INSERT (new entity, set Hash)
key present & info.Hash == new  → SKIP  (unchanged++)
key present & Hash differs/null → UPDATE: new entity, copy Id + CreatedAt
                                  from existing, UpdatedAt = UtcNow, set Hash
```

- The update stub MUST copy the original `Id` **and** `CreatedAt`. EF issues a full-row `UPDATE`; a missing `CreatedAt` clobbers it to `default(DateTime)`.
- `Hash IS NULL` (rows predating the column) falls into the mismatch branch automatically (`null != newHash`) — a one-time lazy-fill UPDATE, then clean skips after.
- NEVER touch `FinancialStatementHasher.FormatValue` stability guarantees (invariant decimal format, `Kind`-independent DateTime, Ordinal property sort, `|` delimiter, `<NULL>` sentinel). Breaking any of them silently breaks change detection. Adding an entity-only field? Add it to `IgnoredProperties` too, or import and backfill will disagree.

Full flow: [Application CLAUDE.md → "Detecting FMP historical restatements"](../../src/MarketPal.Application/CLAUDE.md) and [Common CLAUDE.md → `FinancialStatementHasher`](../../src/MarketPal.Application/Common/CLAUDE.md).

---

## 5. OOM avoidance on bulk writes

Bulk import handlers OOM'd on Cloud Run. The pattern that made them stable is **mandatory** for any handler that writes more than a few hundred rows.

MUST:
- Existence/dedup checks use **projection into a `HashSet`/`Dictionary`**, never `GetBy...` that returns full entities. Loading full rows for an existence check is the #1 OOM cause.
  - ticker→Id: `IStockRepository.GetTickerIdMapAsync(...)` → `Dictionary<string, Guid>` (`AsNoTracking`).
  - existence keys: `GetExistingKeysAsync(...)` → `HashSet<(...)>`, or `GetExistingKeysWithHashAsync(...)` for restatement flows.
- Write in **batches of 2000**, and call `ClearChangeTracker()` after **every** `SaveChangesAsync`:

```csharp
const int batchSize = 2000;
for (var i = 0; i < entities.Count; i += batchSize)
{
    var batch = entities.Skip(i).Take(batchSize).ToList();
    repo.AddRange(batch);           // or UpdateRange(batch)
    await repo.SaveChangesAsync(ct);
    repo.ClearChangeTracker();      // critical — without it EF holds every saved entity
}
```

- Run inserts and updates as **separate batched passes** (`AddRange` pass, then `UpdateRange` pass) — see `SaveInBatchesAsync(toInsert, ...)` then `SaveInBatchesAsync(toUpdate, ...)`.
- Read-only queries MUST be `.AsNoTracking()`.
- Bulk delete → `ExecuteDeleteAsync(...)` (single SQL, bypasses the tracker), not load-then-remove.

NEVER:
- Skip `ClearChangeTracker()` — OOM after a few batches, guaranteed.
- Load full entities just to check "does this key exist".

Reviewer check for any new bulk handler:
```
writes > ~hundreds of rows?
  ├─ existence check via projection (HashSet/Dict)?   no → BLOCK
  ├─ batched at 2000?                                  no → BLOCK
  └─ ClearChangeTracker() after each SaveChanges?      no → BLOCK
```

Repo-side responsibilities: [Persistence CLAUDE.md → "Bulk inserts" / "Read patterns"](../../src/MarketPal.Infrastructure/Persistence/CLAUDE.md) and [database](./database.md).

---

## 6. Write idempotency

Every bulk/import write path MUST be safe to re-run and safe under concurrent double-submit. Two mechanisms, both real in the repo:

- **Unique index on the natural key** — declared in the config via `builder.HasIndex(e => new { ... }).IsUnique()`. Examples: `(StockId, FiscalYear, Period)` on statements; `(StockId, Url, SecuritiesTransacted, TransactionDate, SecurityName)` on insider trades. Include `StockId` in the key for SEC-filing data shared across share classes (GOOGL/GOOG) or the second import collides on duplicate key.
- **`INSERT ... ON CONFLICT (...) DO NOTHING`** for high-concurrency user writes where EF has no native upsert. See `DashboardReadRepository.MarkReadAsync` (`ON CONFLICT ("UserId", "ItemType", "ItemId") DO NOTHING` via `ExecuteSqlRawAsync`). The affected-row count is exactly the number of newly-inserted rows — use it, don't re-query.

Decision:
```
re-import of the same feed?           → unique index + restatement flow (§4) OR existence-skip
concurrent user action (mark read)?   → INSERT ... ON CONFLICT DO NOTHING
in-place restatement of one row?      → UpdateRange with copied Id + CreatedAt (§4)
```

NEVER rely on "check then insert" in two round-trips for concurrent paths — it races the unique index into a 500. Let the DB enforce it.

---

## Pre-commit checklist (parsing/persistence changes)

- [ ] Every new FMP `decimal` goes through `ParseDecimal`/`Clamp`/`ClampNullable` with explicit `(precision, scale)`.
- [ ] Matching `HasPrecision(precision, scale)` added to the entity config in the same change.
- [ ] Every stored/keyed FMP `DateTime` wrapped in `SpecifyKind(..., Utc)`.
- [ ] Restatable statement? Uses `FinancialStatementHasher` + the three-branch flow; update stub copies `Id` + `CreatedAt`.
- [ ] Bulk write batches at 2000 + `ClearChangeTracker()`; existence checks are projections, not full entities.
- [ ] Idempotent: unique index on the natural key (and `ON CONFLICT` for concurrent user writes).
- [ ] Commit message is a clean single line — `Feature add - ...`, `Refactor - ...`, `Docs - ...`. **NEVER** a Claude signature or `Co-Authored-By` line.
