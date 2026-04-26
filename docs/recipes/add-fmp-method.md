# Recipe: Add a new FMP client method

> Read first: `src/MarketPal.Infrastructure/ExternalApis/FinancialModelingPrep/CLAUDE.md`

There are two paths depending on the FMP endpoint:
- **JSON** — most per-ticker endpoints
- **CSV (streaming)** — bulk endpoints (whole-market data)

## Steps (JSON path)

### 1. Add the public DTO (Application layer)

`src/MarketPal.Application/Common/Models/FmpClient/FmpFooData.cs`

```csharp
namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpFooData(
    string Symbol,
    DateTime Date,
    decimal MarketCap,
    decimal CurrentRatio,
    ...);
```

This DTO is what the **handler** sees. Required strings (`Symbol`) are non-nullable here — the client guarantees them.

### 2. Add the interface method

`src/MarketPal.Application/Common/Interfaces/IFmpClient.cs`

```csharp
Task<List<FmpFooData>> GetFooAsync(
    string symbol, int limit = 40, string period = "annual", CancellationToken ct = default);
```

### 3. Add the internal response DTO

At the bottom of `FmpClient.cs` (with the other `internal class FmpXxxResponseDto` definitions):

```csharp
internal class FmpFooResponseDto
{
    public string? Symbol { get; set; }
    public string? Date { get; set; }
    public decimal? MarketCap { get; set; }
    public decimal? CurrentRatio { get; set; }
    // ... all fields nullable here — FMP can omit any
}
```

### 4. Implement the method

```csharp
public async Task<List<FmpFooData>> GetFooAsync(
    string symbol, int limit = 40, string period = "annual", CancellationToken ct = default)
{
    var url = $"/stable/foo?symbol={symbol}&limit={limit}&period={period}&apikey={_apiKey}";

    try
    {
        var response = await _httpClient.GetAsync(url, ct);
        if (!response.IsSuccessStatusCode) return [];

        var items = await response.Content.ReadFromJsonAsync<List<FmpFooResponseDto>>(ct);
        if (items is null || items.Count == 0) return [];

        return items
            .Where(r => !string.IsNullOrEmpty(r.Symbol))
            .Select(r => new FmpFooData(
                Symbol: r.Symbol!,
                Date: DateTime.TryParse(r.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : default,
                MarketCap: Clamp(r.MarketCap, 24, 2),
                CurrentRatio: Clamp(r.CurrentRatio, 18, 6)
            )).ToList();
    }
    catch
    {
        return [];
    }
}
```

**Every numeric must go through `Clamp(..., precision, scale)` matching the DB column.** See the precision table in the FMP CLAUDE.md.

## Steps (CSV / bulk path)

### Same 1-3 (DTO, interface, response DTO)

### 4. Implement with streaming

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

The `MapFoo` helper goes near the other `Map*` helpers — uses `ParseDecimal(...)` (the string-to-decimal version with clamping) for every numeric.

**Don't use `GetStringAsync`** for bulk endpoints — buffers the entire CSV into memory. We've OOM'd on this before.

## Build + verify

```bash
dotnet build
```

Test from a handler that consumes it (or temporarily inject `IFmpClient` into a test endpoint).

## Update documentation

If you introduce a new pattern (e.g. new precision/scale, new error-handling path, new auth scheme on a particular endpoint), update `FinancialModelingPrep/CLAUDE.md`.
