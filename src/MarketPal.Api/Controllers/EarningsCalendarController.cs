using MarketPal.Application.Financials.Queries.GetEarningsCalendar;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Authorize]
[Route("earnings-calendar")]
public class EarningsCalendarController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetEarningsCalendar(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        [FromQuery] int? limit,
        [FromQuery(Name = "tickers")] string[]? tickers,
        CancellationToken ct)
    {
        if (from > to)
            return BadRequest("'from' must be before or equal to 'to'.");

        var effectiveLimit = limit ?? 5;
        if (effectiveLimit < 1)
            return BadRequest("'limit' must be greater than 0.");

        IReadOnlyCollection<string>? tickerList = Request.Query.ContainsKey("tickers")
            ? (tickers ?? [])
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(t => t.Trim().ToUpperInvariant())
                .Distinct()
                .ToList()
            : null;

        var result = await sender.Send(
            new GetEarningsCalendarQuery(from, to, effectiveLimit, tickerList), ct);
        return Ok(result);
    }
}
