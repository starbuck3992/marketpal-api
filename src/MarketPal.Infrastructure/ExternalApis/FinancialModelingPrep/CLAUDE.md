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

⚠️ Consequence: **quota exhaustion (429) is indistinguishable from "no data" at the handler level** — a burned-out key makes every import silently report zero rows. `FmpLoggingHandler` (registered on the HttpClient in DI) logs every non-success FMP status to make this visible in Cloud Run logs; if imports suddenly return empty across unrelated endpoints, check the logs and the FMP dashboard quota first. Import handlers deliberately collect-before-delete, so an empty (quota-dead) response never wipes previously cached data.

## Gotchas

### FMP numbers can break deserialization — parse suspect numeric fields as `double`
`ReadFromJsonAsync` throws (and the client's `catch` returns null, silently discarding the ENTIRE row) when a JSON number can't fit the CLR property type. Two variants seen on `holder-performance-summary`, both of which cost 14 featured investors their AUM + all performance:
1. **Overflow of `decimal`** — `performanceSinceInceptionPercentage = 6.24E+30` (decimal maxes at ~7.9E+28) into a `decimal?` property throws before any `Clamp` runs.
2. **Fractional value into an integer type** — `marketValue = 2660565.18` on older/small quarters into a `long?` throws (Int64 can't hold a fraction).
Rule: for ANY FMP numeric field that could carry an out-of-range or non-integer value (percentages, ratios, "since inception" anything, and money like `marketValue`), type the response DTO property `double?` and map it with **`ClampDoubleNullable(value, precision, scale)`** (nulls NaN/Infinity/out-of-range instead of throwing). `Clamp`/`ClampNullable` only guard values that *already* fit — they can't save you from a deserialization throw. Don't type FMP money/quantity fields as `long?`/`int?` unless you're certain FMP always sends whole numbers.

### Per-ticker endpoints have multiple param shapes
FMP isn't consistent. Some endpoints take `symbol=AAPL` (single), some take `symbols=AAPL,MSFT` (CSV-style). Check the FMP docs before assuming.

### URL-encode symbols with special characters
Index/benchmark tickers contain URL-unsafe characters (e.g. the `^` in `^SP500TR`). `GetHistoricalPriceEodAsync` runs the symbol through `Uri.EscapeDataString(...)` before building the URL — do the same for any new endpoint that may be called with an index symbol. Plain equity tickers are unaffected.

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

### No shares outstanding on stable quote/profile endpoints
`/stable/quote` returns `yearHigh`/`yearLow`/`dayLow`/`dayHigh` but **no `sharesOutstanding`** (that was the legacy v3 quote — verified against FMP's own docs 2026-07). The `/stable/profile-bulk` CSV (which the quote import actually reads) has no shares outstanding either; its 52-week range arrives as a single `range` column (`"169.21-277.32"`) parsed by `ParseRange` in `FmpClient`. `StockQuote.SharesOutstanding` is therefore **approximated as `MarketCap / Price`** in `ImportBulkStockQuotesHandler`. Known skew: for **multi-class issuers** (GOOG/GOOGL, BRK.A/B) FMP's `marketCap` spans all classes while `price` is one class, so the approximation overstates shares and *understates* ownership percentages for those names. If exact figures ever matter, `/stable/shares-float` (per symbol) carries `outstandingShares`.

### Institutional-ownership (13F) endpoints — field-naming pitfalls

The `/institutional-ownership/*` endpoints have the most field-naming inconsistencies in the FMP API. **Hit the endpoint with curl before writing the internal DTO** — assumptions about naming are wrong more often than not.

Known gotchas (caught while building the 13F features):
- A 13F filing can list the **same CUSIP twice** when a holder has both common stock and options on the same security (e.g. Burry on United Therapeutics) — that's why the holdings unique key includes `PutCallShare`. Any import touching 13F positions must handle CUSIP collisions.
- `/holder-performance-summary` confuses two field names: `portfolioSize` is the **count of positions** (e.g. 29 for Berkshire), not the dollar value; the dollar value lives in `marketValue` ($263B).
- `/holder-performance-summary` returns absolute USD performance (`performance1year`) and percentage performance (`performancePercentage1year`) as **separate fields** — the user-facing percentage is the `*Percentage*` variant.
- `/holder-performance-summary` field order is `performance{N}yearRelativeToSP500Percentage`, NOT `performanceRelativeToSP500Percentage{N}Year` — don't trust intuition.
- `/holder-performance-summary` has no `lastFilingDate` or `lastQuarter` field — derive both from `date` (which is the quarter-end date, not the actual filing date).
- `/stable/institutional-ownership/extract-analytics/holder?symbol=&year=&quarter=&page=&limit=` is the **reverse view** — all institutional holders of one stock, ~100/page, sorted by market value desc (verified: Vanguard first for AAPL). Same field family as portfolio-holdings (`securityCusip`, `sharesNumber`, `marketValue`, `changeInSharesNumber`). Feeds the lazy `investors.stock_holders` import.
- `/stable/institutional-ownership/symbol-positions-summary?symbol=&year=&quarter=` — one row: `investorsHolding`, `numberOf13Fshares` (note lowercase `s`), `totalInvested`, `ownershipPercent` (the true all-institutions figure), `putCallRatio`, new/increased/closed/reduced position counts.
- `/stable/institutional-ownership/latest?page=&limit=` is the rolling feed of new 13F submissions, newest first — fields `cik, name, date, filingDate, acceptedDate, formType, link, finalLink`. `date` is the **period of report** (quarter end), not when it was filed; `filingDate`/`acceptedDate` arrive as `"2026-01-08 15:23:04"` with no offset (treated as UTC). Amendments show `formType: "13F-HR/A"`. Used by `CheckNewFilingsCommand` (job `check-13f-filings`).
- `/holder-performance-summary` returns **one row per reported quarter** (newest first), not just a summary — each row carries that quarter's `performancePercentage` and `performanceRelativeToSP500Percentage` (verified against FMP's own how-to sample 2026-07). The client reads the scalars off row 0 and maps the whole list into `Points` (persisted as `investors.performance_points` for the cumulative vs-SPY series; SPY's quarterly return = `performancePercentage − performanceRelativeToSP500Percentage`). **Verified 2026-07** against Q3 2025: the relative field is an arithmetic difference of percentages, and the benchmark is the S&P 500 **price return** (ex-dividends — derived 7.79% vs actual ~7.8% price / 8.1% total return). Portfolio returns are dividend-free too, so the comparison is like-for-like — but don't expect the chart to match published *total*-return index numbers.
- 13F filings are due ~45 days after quarter end (mid-Feb / mid-May / mid-Aug / mid-Nov). FMP populates a quarter only after deadline + processing.
- Some CIKs aren't in the performance-summary dataset even though `/extract` returns positions for them — the handler should log and continue, not fail. Smaller / less-tracked funds are most likely to fall in this gap.

Gotchas for the v4 endpoints used by the `investors.*` refactor (curl-verified 2026-06-23):
- `/api/v4/institutional-ownership/list` is on `/api/v4/`, NOT `/stable/`. Returns `{cik, name}` only — no `sicCode`, no `websiteUrl`. **Not paginated** — returns full 917 KB array of ~12,045 filers in one response.
- `/api/v4/institutional-ownership/portfolio-holdings?cik=&date=YYYY-MM-DD&page=0` is the per-filer per-quarter holdings endpoint with analytics baked in. Page size is **100**, 0-indexed. Use the (date) form, NOT (year, quarter). To get available dates use `/stable/institutional-ownership/dates?cik=` (returns `[{date, year, quarter}]`).
- `/api/v4/institutional-ownership/portfolio-holdings` field-name gotchas: `securityCusip` (not `cusip`), `sharesNumber` (not `shares`), `marketValue` (not `value`), `changeInSharesNumber` (= our `SharesDelta`).
- `/api/v4/institutional-ownership/portfolio-holdings.putCallShare` value is `"Share"` for common stock (not `"COMMON"`). Normalize via existing `NormalizePutCallShare` helper.
- `/api/v4/institutional-ownership/portfolio-holdings.firstAdded` is ISO date `"YYYY-MM-DD"` (not `"Q1 2016"` string). Parse to `DateOnly` in the internal DTO; convert to `"Q1 2016"` display format in the handler.
- `/api/v4/institutional-ownership/portfolio-holdings.holdingPeriod` is in **quarters**, not years (39 quarters = ~10 years).
- The `?cik=&year=&quarter=` form of `/stable/institutional-ownership/extract-analytics/holder` does NOT exist. The endpoint at that path takes `?symbol=` and is the **reverse view** (all holders of a stock). For the per-filer-per-quarter holdings + analytics, use `/api/v4/institutional-ownership/portfolio-holdings` instead.
- `/stable/symbol-change` vs `/api/v4/symbol_change`: **use stable** (v4 is on FMP's deprecation path). ⚠️ stable **defaults to the ~100 most-recent renames** — the client passes `?limit=10000` to pull the **ENTIRE history every run** (back to 1969, ~5.4k rows; verified to return the full set with decades of headroom). The import is append-only + deduped, so re-pulling the whole list each run is idempotent and cheap, and a missed run can never drop old renames. Field is `companyName` (v4 used `name`); the internal DTO property is `CompanyName`, bound case-insensitively. **Drop the `limit` and it collapses to ~100 rows** — old renames like ZI→GTM (2025-05-13) fall off and the resolver silently fails to link them, so a high explicit limit is mandatory (don't set it absurdly high either — if FMP rejects the value the client's catch returns empty and the import silently no-ops).

## Recipe

To add a new FMP method, see `docs/recipes/add-fmp-method.md`.
