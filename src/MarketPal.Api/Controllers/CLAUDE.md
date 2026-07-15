# API Controllers

Thin HTTP-to-MediatR translation layer. **No business logic** — controllers receive a request, dispatch a command/query via `ISender`, and translate the result record into an HTTP response.

## File layout

One controller per top-level domain:
| Controller | Route | Domain |
|---|---|---|
| `StocksController` | `/stocks` | Stock detail + search (incl. `/stocks/{ticker}/investors`); JWT-protected |
| `FinancialsController` | `/stocks/{ticker}` | Income/balance/cashflow/ratios/etc. |
| `WatchlistController` | `/watchlist` | Watchlists + favorites |
| `InvestorsController` | `/investors` | Read endpoints for curated 13F investors (list, detail, quarters, holdings, transactions, performance); JWT-protected |
| `AdminImportController` | `/admin/import` | Manual FMP import triggers |
| `AdminInvestorsController` | `/admin/investors` | Investors-domain admin ops (filer-list sync, per-filer 13F sync, featured-persons seed) |
| `AuthController` | `/auth` | Login (email + Discord OAuth), register, change/link credentials, account deletion (anonymize), `me`, language |
| `AlertsController` | `/alerts` | User-defined alerts (metric-threshold + report-event) CRUD + metric catalog; JWT-protected |

Inline request DTOs (`record`) at the bottom of the controller file when they're only used by that controller — no need for a separate file.

## Endpoint conventions

### Signature shape
```csharp
[HttpGet("foo")]
public async Task<IActionResult> GetFoo(
    string ticker,                                      // route param
    [FromQuery] int? limit,                             // optional query
    [FromQuery] string period,                          // required query
    [FromQuery] string[]? properties,                   // comma-separated array (model binder handles it)
    CancellationToken ct)
{
    var result = await sender.Send(
        new GetFooQuery(ticker, limit ?? DefaultLimit, period, properties), ct);

    if (!result.StockFound) return NotFound();
    if (!result.ValidPeriod) return BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, FY, or quarter.");
    return Ok(result.Data);
}
```

### Result-flag → HTTP-code mapping
| Result flag | HTTP status | Body |
|---|---|---|
| `StockFound: false` (or generic "thing not found") | `404 Not Found` | (none) |
| `ValidPeriod: false` (or generic input validation) | `400 Bad Request` | error string |
| `Outcome: DuplicateName` (uniqueness conflicts) | `409 Conflict` | error string |
| `Outcome: InvalidName` (validation) | `400 Bad Request` | error string |
| Created (POST) | `201 Created` | `{ id }` |
| Renamed/Deleted (PATCH/DELETE) | `204 No Content` | (none) |
| Read success | `200 OK` | `result.Data` |

### Authorization
- Class-level `[Authorize]` is the default. JWT-protected.
- Use `[AllowAnonymous]` selectively if a single endpoint should be public (rare).
- Get the user ID via the helper:
  ```csharp
  if (!TryGetUserId(out var userId)) return Unauthorized();
  // userId is Guid
  ```
  Each user-scoped controller has this helper at the bottom — copy it from `WatchlistController`.

### Comma-separated arrays
`?properties=Revenue,NetIncome` → bind as `[FromQuery] string[]?`. The `CommaSeparatedArrayModelBinderProvider` (registered in `Program.cs`) handles the splitting. **Don't** parse the comma-separated string yourself.

### DefaultLimit
Most list endpoints use `limit ?? DefaultLimit` where `DefaultLimit` is a private const on the controller (typically `5`). Keeps query params optional.

## Where to put the validation

| Validation | Where it goes |
|---|---|
| Format check (e.g. `period in {Q1, Q2, Q3, Q4, FY, quarter}`) — cheap | Controller (early exit before MediatR call) **or** handler — both are fine. Match what the handler currently does. |
| Existence check (e.g. ticker in DB) | Handler |
| Cross-record validation (uniqueness, ownership) | Handler |

If the same check appears in 2+ endpoints, push it into the handler so it's enforced regardless of how the command is dispatched.

## Adding new endpoints

See `docs/recipes/add-endpoint.md` for the full walkthrough.

The short version:
1. Define `Query`/`Command` + result `record` in `Application/{Feature}/Queries|Commands/`.
2. Implement the handler in the same folder.
3. (If reading) add a repo method in `Application/Common/Interfaces/I{Entity}Repository.cs` and `Infrastructure/.../{Entity}Repository.cs`.
4. Add the controller endpoint here, mapping result flags to HTTP codes.
5. Build → smoke test in Scalar (`/scalar/v1`).

## Gotchas

### `[Authorize]` toggle for local testing
The `FinancialsController` `[Authorize]` attribute is sometimes commented out locally for FE testing. **Don't commit that toggle.** When committing, restore `[Authorize]` first.

### Result record discriminated unions
Don't return raw bool flags from a handler that has > 2 outcomes (success/failure/conflict/invalid). Use an `enum` outcome on the result record so the controller `switch` is exhaustive:
```csharp
return result.Outcome switch
{
    CreateWatchlistOutcome.Created => Created(string.Empty, new { id = result.WatchlistId }),
    CreateWatchlistOutcome.InvalidName => BadRequest("Name is required..."),
    CreateWatchlistOutcome.DuplicateName => Conflict("..."),
    _ => StatusCode(500)
};
```

### Don't leak existence info
For ownership-protected resources (watchlists, etc.), if the user isn't the owner, return `404 Not Found` — not `403 Forbidden`. Otherwise you're confirming the resource exists to a non-owner.

### Model binding errors → 400 by default
ASP.NET will return 400 for malformed query params (e.g., `?limit=abc`) before your handler runs. You don't need to validate that yourself.

### CORS
Allowed origins are configured via `Cors__AllowedOrigins__N` env vars (one per index). Adding a new frontend domain doesn't need code — add it to Cloud Run env vars and redeploy.
