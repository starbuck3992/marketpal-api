# Application/Common — Shared Utilities

Cross-cutting helpers used by multiple handlers. Each is reflection-based and caches its work in a `static readonly ConcurrentDictionary<Type, ...>` so the cost is paid once per type.

## Available utilities

### `YoyGrowthCalculator`
Computes Year-over-Year growth percentages on-demand and writes them onto the matching `{X}YoyGrowth` DTO field.

**Use when**: A query returns time-series financial data and the FE wants growth alongside raw values.

**Convention**: Entity has property `Revenue`; DTO has both `Revenue` and `RevenueYoyGrowth` (nullable decimal). The calculator finds the pairing automatically.

**How handlers call it** (Income/Balance/CashFlow/KeyMetrics/Ratios):
```csharp
var extraRecords = periods.Contains("FY") ? 1 : 4;
var statements = await repo.GetByStockIdAsync(stockId, request.Limit + extraRecords, periods, ct);

var dtos = YoyGrowthCalculator.WithGrowth(
    statements,
    s => new IncomeStatementDto(...),  // base mapper, growth fields default to null
    s => s.FiscalYear,
    s => s.Period,
    request.Limit);
```

The handler **fetches `limit + N` extra records** (1 for FY, 4 for quarter) so growth on the oldest visible row can still be computed against its prior-year peer. `WithGrowth` then trims the list back to `request.Limit` before returning.

**Edge case**: When previous-year value is `0` or missing → growth field stays `null` (intentional; never returns `Infinity` or `0%`).

### `PropertyFilter`
Nulls out non-requested `decimal?` fields on a DTO so endpoints can return a partial payload via `?properties=Revenue,NetIncome`.

**Use when**: An endpoint accepts a `properties` query param to limit which fields are populated.

**Convention**:
- Only `decimal?` properties on the DTO are filterable. Metadata (`Date`, `Period`, `FiscalYear`, `ReportedCurrency`) is preserved automatically because those are non-nullable types.
- Case-insensitive matching — handlers must use `PropertyFilter.Normalize()` to build the HashSet.
- Auto-includes the matching `{X}YoyGrowth` field when the base property is requested.

**How handlers call it**:
```csharp
PropertyFilter.Apply(dtos, PropertyFilter.Normalize(request.Properties));
```

**⚠️ Generic overload gotcha**: `Apply` is exposed only as `Apply<TDto>(IEnumerable<TDto> dtos, ...)`. There **is no single-DTO overload** because `List<TDto>` would also satisfy `Apply<TDto>(TDto dto, ...)` and the compiler picked the wrong one (silently treating the list as a single object, finding zero `decimal?` properties on `List<T>`, and doing nothing). Don't add a single-DTO public overload — keep that path private.

### `InsiderTradeClassifier`
Maps raw FMP insider-trade fields to FE-friendly category, sentiment, and form-type-base labels.

**Use when**: Mapping insider trade entities to DTOs in a query handler.

**Public methods** (all static, pure):
- `GetCategory(transactionType)` → `OpenMarketBuy` / `OpenMarketSell` / `OptionExercise` / `Award` / `Gift` / `Other`
- `GetSentiment(transactionType)` → `Bullish` / `Bearish` / `Neutral`
- `GetTransactionValue(securitiesTransacted, price)` → `decimal`
- `GetPercentageOfHoldings(securitiesTransacted, securitiesOwned, acquisitionOrDisposition)` → `decimal?` (% of pre-transaction position)
- `GetFormTypeBase(formType)` → strips `/A` suffix so `4` and `4/A` both filter as `4`

**Convention**: Constants for category/sentiment values are exposed as `public const string` (e.g., `CategoryOpenMarketBuy`). FE relies on these literal values — don't rename without coordinating.

## Pattern: when to add another helper here

A utility belongs in `Application/Common/` when:
1. It's used (or will be used) by **2+ handlers**.
2. It does pure transformation — no I/O, no DB, no HTTP.
3. It's stateless apart from internal caches.

If only one handler uses it, keep the helper local (private static method on the handler or in the same folder).

## Pattern: reflection + caching

All three utilities use the same caching shape:

```csharp
private static readonly ConcurrentDictionary<Type, PropertyInfo[]> Cache = new();

var props = Cache.GetOrAdd(typeof(TDto), GetFilterableProperties);
```

**Don't** look up properties on every call — it's expensive. Always cache by `Type`.

## Gotchas

- **Init-only setters**: DTOs are records with positional params, which compile to init-only setters. Reflection's `PropertyInfo.SetValue(...)` works on init-only setters at runtime — no special handling needed.
- **`typeof(decimal?)` vs `Nullable.GetUnderlyingType()`**: Both work, but prefer `Nullable.GetUnderlyingType(p.PropertyType) == typeof(decimal)` — it's more explicit and survives edge cases (e.g., open generic types).
- **Generic overload ambiguity**: When a method takes `T` and another takes `IEnumerable<T>`, calling with a `List<X>` is ambiguous (a `List<X>` IS a `T`). Either rename one method or make the single-item overload private. See `PropertyFilter` for the cautionary tale.
