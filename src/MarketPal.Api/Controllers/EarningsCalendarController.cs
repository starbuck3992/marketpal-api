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
        [FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct)
    {
        if (from > to)
            return BadRequest("'from' must be before or equal to 'to'.");

        var result = await sender.Send(new GetEarningsCalendarQuery(from, to), ct);
        return Ok(result);
    }
}
