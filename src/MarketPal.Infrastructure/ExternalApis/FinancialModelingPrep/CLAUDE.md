# FMP Client (Financial Modeling Prep)

The single HTTP client to FMP. All methods live in `FmpClient.cs` along with the internal response DTOs they parse into. The interface is `IFmpClient` in `Application/Common/Interfaces/`.

## Two response paths

FMP has two flavors of endpoints:

### 1. JSON endpoints (per-ticker, per-symbol, etc.)
Standard JSON responses. Pattern:

```csharp
public async Task<List<FmpFooData>> GetFooAsync(string symbol, ..., CancellationToken ct = default)
{
    var url = $"/stable/foo?symbol={symbol}&apikey={_apiKey}";

    try
    {
        var response = await _httpClient.GetAsync(url, ct);
        if (!response.IsSuccessStatusCode) return [];

        var items = await response.Content.ReadFromJsonAsync<List<FmpFooResponseDto>>(ct);
        if (items is null || items.Count == 0) return [];

        return items
            .Where(r => !string.IsNullOrEmpty(r.Symbol) /* + any required-field guards */)
            .Select(r => new FmpFooData(
                Symbol: r.Symbol!,
                Date: DateTime.TryParse(r.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : default,
                MarketCap: Clamp(r.MarketCap, 24, 2),
                CurrentRatio: Clamp(r.CurrentRatio, 18, 6),
                ...
            )).ToList();
    }
    catch
    {
        return [];
    }
}
```

### 2. Bulk CSV endpoints
Return CSV, often huge. **Must stream** — loading the whole CSV into a string OOM'd Cloud Run.

```csharp
public async Task<List<FmpFooData>> GetBulkFooAsync(int year, string period, CancellationToken ct = default)
{
    var url = $"/stable/foo-bulk?year={year}&period={period}&apikey={_apiKey}";

    using var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
    if (!response.IsSuccessStatusCode) return [];

    await using var stream = await response.Content.ReadAsStreamAsync(ct);
    using var reader = new StreamReader(stream);
    using var csv = new CsvReader(reader, CreateCsvConfig());

    var records = csv.GetRecords<FmpFooResponseDto>().ToList();

    return records.Count == 0
        ? []
        : records.Select(MapFoo).ToList();
}
```

Use the shared `CreateCsvConfig()` helper — it sets `PrepareHeaderForMatch = lower` and disables strict validation.

## Decimal handling — non-negotiable

**Every** numeric field from FMP must go through `Clamp(value, precision, scale)` so it can't overflow the DB column. The precision/scale must match the `HasPrecision()` in the entity configuration.

Reference scales:
| Use case | Precision/scale | Example fields |
|---|---|---|
| Absolute money (large) | `24, 2` | MarketCap, EnterpriseValue, WorkingCapital, FreeCashFlow |
| Ratios / percentages | `18, 6` | CurrentRatio, ReturnOnEquity, EvToEbitda |
| Per-share / Graham | `18, 4` | EPS, GrahamNumber, GrahamNetNet, Price |
| Securities counts | `18, 4` | SecuritiesOwned, SecuritiesTransacted (decimal — see gotcha below) |

For string-to-decimal parsing (CSV path), use `ParseDecimal(value, precision, scale)`. It handles:
- Scientific notation (`4.44e-16`) via `NumberStyles.Float`
- The literal string `"infinity"` → returns `0`
- Empty / whitespace → returns `0`
- Out-of-range values → clamped to ±max representable at the given precision

For nullable JSON values (`decimal?`), use `Clamp(decimal? value, ...)` overload — same clamping applied.

## Internal response DTOs

The DTOs that match FMP's JSON shape live **in the same file as `FmpClient.cs`** and are marked `internal`. They're for serialization only; they never leave the Infrastructure layer.

```csharp
internal class FmpFooResponseDto
{
    public string? Symbol { get; set; }
    public string? Date { get; set; }
    public decimal? MarketCap { get; set; }
    // ...
}
```

The public DTO returned to handlers is in `Application/Common/Models/FmpClient/FmpFooData.cs` — that one is a `record` and never has `?` on `Symbol` etc. (the client guarantees them post-mapping).

## Error handling

- HTTP non-success → return empty list / `null`. Don't throw.
- JSON deserialization failure (catch in `try/catch`) → return empty list / `null`.
- The handler decides what to do with empty results (log + early return is the standard pattern).

This keeps the handler layer simple and resilient to FMP outages.

## Gotchas

### Per-ticker endpoints have multiple param shapes
FMP isn't consistent. Some endpoints take `symbol=AAPL` (single), some take `symbols=AAPL,MSFT` (CSV-style). Check the FMP docs before assuming.

### Insider trades quantity types
`SecuritiesOwned` and `SecuritiesTransacted` were originally typed `long` (whole-share counts) but FMP returns fractional values (e.g., from RSU vesting). They're now **`decimal` with `HasPrecision(18, 4)`**. Don't change them back without checking sample data — you'll start getting `JsonException` parse failures.

### Composite uniqueness for cross-listed companies
For data like insider trades that comes from SEC filings shared across share classes (GOOGL/GOOG), the unique index on the entity **must include `StockId`**. Otherwise the second class import fails with `duplicate key value` because the URL/transaction-date combo collides. See `Persistence/CLAUDE.md`.

### DateTime.Kind for HashSet comparisons
When you build a `HashSet<(..., DateTime, ...)>` for dedup against existing DB rows, the DB returns `Kind=Utc`. The FMP-parsed `DateTime` is `Kind=Unspecified`. They are **not equal** in a HashSet even though the moment is identical. Always wrap FMP-parsed dates in `DateTime.SpecifyKind(d, DateTimeKind.Utc)` **before** putting them in the comparison key.

### "Helpful" CSV headers
FMP sometimes ships CSV headers like `evToEBITDA` (PascalCase mid-acronym) that don't directly match a C# property. The `PrepareHeaderForMatch = lower` config + `CsvHelper.Configuration.Attributes.NameAttribute` on the response DTO is how we paper over this. If a new FMP field doesn't bind, lowercase comparison is your first thing to check.

### Add the `IFmpClient` method too
Every public method in `FmpClient.cs` must also be declared on `IFmpClient` in `Application/Common/Interfaces/`. The Application layer only sees the interface.

## Recipe

To add a new FMP method, see `docs/recipes/add-fmp-method.md`.
