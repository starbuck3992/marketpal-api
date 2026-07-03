# FMP Integration Principles

Rules for wiring a new Financial Modeling Prep (FMP) data source into the API end to end.
Applies to: coding agent + reviewer + humans

> Step-by-step walkthrough: [../recipes/add-fmp-method.md](../recipes/add-fmp-method.md)
> Deep reference + gotchas: [../../src/MarketPal.Infrastructure/ExternalApis/FinancialModelingPrep/CLAUDE.md](../../src/MarketPal.Infrastructure/ExternalApis/FinancialModelingPrep/CLAUDE.md)
> Related: [data-parsing.md](data-parsing.md) · [database.md](database.md) · [architecture.md](architecture.md) · [third-party-integration.md](third-party-integration.md) · [shared-utilities.md](shared-utilities.md) · [testing.md](testing.md) · [code-review.md](code-review.md) · [feature-workflow.md](feature-workflow.md)

There is exactly ONE HTTP client to FMP: `FmpClient` (implements `IFmpClient`). All FMP calls go through it. NEVER `new HttpClient()` or call FMP from any other class.

---

## MUST-HAVE checklist — new FMP data source, end to end

Do these in order. All five are required before the source is "done".

1. **Public DTO** — add `Fmp{Thing}Data` (a `record`, non-nullable required fields) in `src/MarketPal.Application/Common/Models/FmpClient/`. This is what handlers see.
2. **Interface method** — declare it on `IFmpClient` (`src/MarketPal.Application/Common/Interfaces/IFmpClient.cs`). The Application layer only sees the interface. A method that is not on `IFmpClient` is unreachable — reviewer MUST reject.
3. **Internal response DTO** — add `internal class Fmp{Thing}ResponseDto` at the BOTTOM of `FmpClient.cs` (same file), all fields nullable. NEVER a separate file, NEVER `public`.
4. **Implement the method** in `FmpClient.cs` — pick the JSON or CSV path (below). Every numeric goes through `Clamp`/`ParseDecimal`.
5. **Build + smoke-test** — `dotnet build`, then exercise it from the consuming handler. Curl the raw endpoint FIRST if field names are uncertain (see field-naming rule).

Do NOT skip 1–3 by returning the internal DTO to a handler — the internal DTO NEVER leaves Infrastructure.

---

## JSON vs CSV — decide first

```
Endpoint returns...
├─ JSON (per-ticker, per-symbol, most /stable/* single-entity)  → JSON path
└─ CSV  (bulk / whole-market, e.g. *-bulk endpoints)            → CSV streaming path
```

The bulk company-profile endpoint (`/stable/profile-bulk`) is CSV, not JSON. Income / balance-sheet / cash-flow / key-metrics bulk endpoints are CSV too.

### JSON path — rules
- `await _httpClient.GetAsync(url, ct)`, then `ReadFromJsonAsync<List<Fmp{Thing}ResponseDto>>(ct)`.
- Guard: `if (!response.IsSuccessStatusCode) return [];` and null/empty checks.
- Filter out rows missing required fields (`.Where(r => !string.IsNullOrEmpty(r.Symbol))`) before mapping.
- Wrap the body in `try { … } catch { return []; }`.

### CSV streaming path — rules
- MUST stream: `GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct)` → `ReadAsStreamAsync` → `StreamReader` → `CsvReader`.
- NEVER `GetStringAsync` / buffer the whole CSV. Loading the full CSV into a string OOM'd Cloud Run. Reviewer MUST reject `GetStringAsync` on a bulk endpoint.
- MUST use the shared `CreateCsvConfig()` for the `CsvReader` — do not hand-roll a `CsvConfiguration`.
- Map with a `private static Fmp{Thing}Data Map{Thing}(Fmp{Thing}ResponseDto r)` helper next to the other `Map*` helpers; use `ParseDecimal(...)` (string→decimal) for every numeric.

`CreateCsvConfig()` (in `FmpClient.cs`) is the single source of CSV behavior:
```csharp
new(CultureInfo.InvariantCulture) {
    PrepareHeaderForMatch = args => args.Header.ToLower(),   // headers matched case-insensitively
    MissingFieldFound = null,                                // FMP omits fields freely
    HeaderValidated = null,
    BadDataFound = null,
}
```
`PrepareHeaderForMatch` lowercases every header, so property matching is case-insensitive. FMP ships PascalCase-mid-acronym headers like `evToEBITDA`; if a field won't bind, check the lowercased match first, then reach for a `CsvHelper` `[Name("...")]` attribute on the response DTO.

---

## Decimal parsing — non-negotiable

FMP sends scientific notation (e.g. `4.44e-16`), the literal `"infinity"`, and blanks. EVERY numeric field MUST go through a clamp helper — NEVER `decimal.Parse` / `Convert.ToDecimal` raw, NEVER assign an FMP number straight to a DTO.

Helpers live in `FmpClient.cs`:

| Helper | Input | Use when | Missing/blank → |
|---|---|---|---|
| `ParseDecimal(string?, precision, scale)` | string (CSV path) | CSV mapping | `0m` |
| `Clamp(decimal?, precision, scale)` | `decimal?` (JSON path) | JSON mapping | `0m` |
| `ClampNullable(decimal?, precision, scale)` | `decimal?` | field is genuinely optional (premium-gated / sparse) — preserve `null` | `null` |

`ParseDecimal` parses with `NumberStyles.Float` + `InvariantCulture` (handles scientific notation), treats `"infinity"` and blank/whitespace as `0m`, and never throws (catches → `0m`). Both `Clamp` and `ParseDecimal` route through `ClampToPrecision`, which rounds `AwayFromZero` to `scale` and caps at ±max representable for `(precision, scale)`.

Default precision/scale is `(24, 2)` — pass explicit values whenever the column differs.

---

## Precision MUST match the EF column

The `(precision, scale)` you pass to `Clamp`/`ParseDecimal` MUST equal the `HasPrecision(precision, scale)` on the target column's EF configuration. A mismatch either silently truncates data or lets a value overflow the column at `SaveChanges`. Reviewer MUST cross-check both numbers.

The canonical precision/scale table is [database.md §4](database.md) — do not restate it here. Cross-check the clamp `(precision, scale)` against that table AND the target column's `HasPrecision`; they MUST be identical.

When adding a new numeric field: set `HasPrecision` in the entity config first, then pass the SAME numbers to the client's clamp.

---

## Config: base URL + API key

- **Base URL** — `Fmp:BaseUrl`, applied as `HttpClient.BaseAddress` in `DependencyInjection.cs` (`AddHttpClient<IFmpClient, FmpClient>`), default `https://financialmodelingprep.com`. All URLs in `FmpClient` are relative (`/stable/...`, `/api/v4/...`). NEVER hardcode the host in a method.
- **API key** — `Fmp:ApiKey`, read once in the `FmpClient` constructor into `_apiKey` (throws `InvalidOperationException` if unset). Append `&apikey={_apiKey}` to every URL. NEVER read the key elsewhere or log it.
- Local secrets live in `appsettings.Development.json`, which is **gitignored** — a new dev must create it. NEVER commit a real key.
- `__` maps to `:` in env vars (Cloud Run): `Fmp__ApiKey`, `Fmp__BaseUrl`.

Note: config keys are case-insensitive in .NET — existing code reads `configuration["fmp:BaseUrl"]` and `configuration["Fmp:ApiKey"]`. Prefer the documented `Fmp:*` casing in new code.

---

## Pagination — bulk `part=` loops

Whole-market bulk endpoints are split across parts (`part=0`, `part=1`, …); FMP returns ~15,000+ profile rows this way. The client method takes a single `int part`; the **handler** loops:

```csharp
var part = 0;
while (true) {
    var rows = await _fmpClient.GetBulk{Thing}Async(part, ct);
    if (rows.Count == 0) break;   // empty part = end of data
    await Upsert{Thing}Async(rows, part, ct);
    part++;
}
```
Rules: loop lives in the handler, not the client; terminate on the first empty part; NEVER hardcode a part count. Pattern reference: `ImportBulkCompanyProfilesHandler`. Some newer paginated endpoints are `page`-based and 0-indexed with fixed page sizes (e.g. v4 portfolio-holdings, page size 100) — check the endpoint before assuming.

---

## Restatement hashing — statement-type data

FMP retroactively **restates** historical Income / Balance / Cash-Flow statements WITHOUT changing the natural key `(StockId, FiscalYear, Period)`, so a "key exists → skip" import silently misses restatements. Any new **statement-type** source MUST use the hash-based three-branch import (`Hash` column + `FinancialStatementHasher.Compute` + insert / skip-if-hash-matches / update-in-place-if-differs).

Canonical rules + the exact flow live in [data-parsing.md §4](data-parsing.md). Non-statement snapshot data (quotes, profiles) does not need this.

---

## Error handling

- HTTP non-success → return `[]` / `null`. NEVER throw out of the client.
- Deserialization / parse failure → caught, return `[]` / `null` (JSON path wraps in `try/catch`; `ParseDecimal` self-catches).
- The **handler** decides what an empty result means (standard: log + early return). Keep the client resilient to FMP outages so a bad FMP response never 500s the API.

---

## Field-naming: curl before you code

FMP field names are inconsistent across endpoints (`cusip` vs `securityCusip`, `shares` vs `sharesNumber`, `value` in whole USD on one endpoint and thousands on another; `/stable/` vs `/api/v4/` return different field names for the same concept). Wrong assumptions here are the #1 source of silent-null / parse bugs.

Rule: before writing the internal response DTO for an unfamiliar endpoint, `curl` it with a known symbol/holding and read the actual JSON. Institutional-ownership (13F) endpoints are the worst offenders — the FMP `CLAUDE.md` has a curl-verified catalogue; consult it.

---

## Reviewer quick-reject list

- FMP called outside `FmpClient` / a raw `new HttpClient()`.
- Client method with no matching `IFmpClient` declaration.
- Response DTO that is `public` or in its own file.
- `GetStringAsync` (or full-buffer read) on a bulk CSV endpoint.
- A numeric assigned without `Clamp` / `ParseDecimal` / `ClampNullable`.
- `Clamp`/`ParseDecimal` `(precision, scale)` not equal to the column's `HasPrecision`.
- Hardcoded host or API key; key read outside the constructor; key logged.
- New statement-type source without the `Hash` restatement path.

---

## Commit hygiene

Single-line messages: `Feature add - wire FMP dividends bulk source`, `Refactor - ...`, `Docs - ...`. NEVER add a Claude signature or a `Co-Authored-By` line. See [feature-workflow.md](feature-workflow.md).
