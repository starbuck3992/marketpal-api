using System.Security.Claims;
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
        [FromQuery] bool favoritesOnly,
        CancellationToken ct)
    {
        if (from > to)
            return BadRequest("'from' must be before or equal to 'to'.");

        var effectiveLimit = limit ?? 5;
        if (effectiveLimit < 1)
            return BadRequest("'limit' must be greater than 0.");

        Guid? userId = null;
        if (favoritesOnly)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdClaim is null || !Guid.TryParse(userIdClaim, out var parsedUserId))
                return Unauthorized();
            userId = parsedUserId;
        }

        var result = await sender.Send(
            new GetEarningsCalendarQuery(from, to, effectiveLimit, favoritesOnly, userId), ct);
        return Ok(result);
    }
}
