# Recipe: Add a new API endpoint

End-to-end walkthrough. Example: adding `GET /stocks/{ticker}/foo`.

> Read these first if unfamiliar:
> - `src/MarketPal.Application/CLAUDE.md`
> - `src/MarketPal.Api/Controllers/CLAUDE.md`

## Steps

### 1. Define the query (or command) + result record

`src/MarketPal.Application/Foo/Queries/GetFoo/GetFooQuery.cs`

```csharp
using MarketPal.Application.Foo.Dtos;
using MediatR;

namespace MarketPal.Application.Foo.Queries.GetFoo;

public record GetFooQuery(string Ticker, int Limit) : IRequest<GetFooResult>;

public record GetFooResult(bool StockFound, List<FooDto> Data);
```

For multi-outcome operations, use an `enum` outcome — see `Application/CLAUDE.md`.

### 2. Define the DTO

`src/MarketPal.Application/Foo/Dtos/FooDto.cs`

```csharp
namespace MarketPal.Application.Foo.Dtos;

public record FooDto(
    DateOnly Date,             // metadata stays non-nullable
    string Period,
    int FiscalYear,
    decimal? Value);           // numeric fields nullable if endpoint supports `properties` filter
```

If the endpoint will support `?properties=...`, all numeric fields must be `decimal?` so `PropertyFilter` can null them out.

### 3. (If reading from DB) Add a repo method

**Interface** in `src/MarketPal.Application/Common/Interfaces/IFooRepository.cs`:
```csharp
Task<List<Foo>> GetByStockIdAsync(Guid stockId, int limit, CancellationToken ct = default);
```

**Implementation** in `src/MarketPal.Infrastructure/Persistence/Repositories/FooRepository.cs`:
```csharp
public async Task<List<Foo>> GetByStockIdAsync(Guid stockId, int limit, CancellationToken ct = default)
{
    return await _context.Foos
        .AsNoTracking()
        .Where(f => f.StockId == stockId)
        .OrderByDescending(f => f.Date)
        .Take(limit)
        .ToListAsync(ct);
}
```

Read patterns and bulk-write patterns: see `Infrastructure/Persistence/CLAUDE.md`.

### 4. Implement the handler

`src/MarketPal.Application/Foo/Queries/GetFoo/GetFooHandler.cs`

```csharp
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Foo.Dtos;
using MediatR;

namespace MarketPal.Application.Foo.Queries.GetFoo;

public class GetFooHandler(
    IStockRepository stockRepository,
    IFooRepository fooRepository)
    : IRequestHandler<GetFooQuery, GetFooResult>
{
    public async Task<GetFooResult> Handle(GetFooQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetFooResult(StockFound: false, Data: []);

        var entities = await fooRepository.GetByStockIdAsync(stock.Id, request.Limit, ct);

        var dtos = entities.Select(e => new FooDto(
            Date: e.Date,
            Period: e.Period,
            FiscalYear: e.FiscalYear,
            Value: e.Value
        )).ToList();

        return new GetFooResult(StockFound: true, Data: dtos);
    }
}
```

Use **primary constructor injection**. Keep handlers thin.

### 5. Add the controller endpoint

In the appropriate controller (`FinancialsController.cs` for stock-financials data, etc.):

```csharp
[HttpGet("foo")]
public async Task<IActionResult> GetFoo(
    string ticker,
    [FromQuery] int? limit,
    CancellationToken ct)
{
    var result = await sender.Send(
        new GetFooQuery(ticker, limit ?? DefaultLimit), ct);

    if (!result.StockFound) return NotFound();
    return Ok(result.Data);
}
```

Map result flags to HTTP codes per `Controllers/CLAUDE.md`.

### 6. Build + smoke test

```bash
dotnet build
```

Then run the API locally and exercise via Scalar at `/scalar/v1` or `curl`.

## Optional steps

- **`?properties=...` filter**: add `string[]? Properties` to the query record and `PropertyFilter.Apply(dtos, PropertyFilter.Normalize(request.Properties));` before returning. See `Application/Common/CLAUDE.md`.
- **YoY growth fields**: if returning time-series data, use `YoyGrowthCalculator.WithGrowth(...)` and add matching `{X}YoyGrowth` fields to the DTO. See `Application/Common/CLAUDE.md`.
- **On-demand FMP import**: if the data isn't in DB yet, fetch from FMP first. Pattern: count records → if below threshold → import → query DB → map to DTOs. See `GetInsiderTradesHandler` for an example.
- **Authentication**: controller already has `[Authorize]` at class level. If your endpoint needs the user ID, use the `TryGetUserId(out var userId)` helper and return `Unauthorized()` if false.

## Update documentation

If your new endpoint introduces a new pattern or convention, update:
- `Controllers/CLAUDE.md` — if the endpoint conventions change
- Root `CLAUDE.md` — if it adds to the public API endpoints table
