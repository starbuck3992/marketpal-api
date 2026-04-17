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
        [FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] int? limit, CancellationToken ct)
    {
        if (from > to)
            return BadRequest("'from' must be before or equal to 'to'.");

        var effectiveLimit = limit ?? 5;
        if (effectiveLimit < 1)
            return BadRequest("'limit' must be greater than 0.");

        var result = await sender.Send(new GetEarningsCalendarQuery(from, to, effectiveLimit), ct);
        return Ok(result);
    }
}
