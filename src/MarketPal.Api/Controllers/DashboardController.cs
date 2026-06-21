using System.Security.Claims;
using MarketPal.Application.Dashboard.Queries.GetDashboardEarnings;
using MarketPal.Application.Dashboard.Queries.GetDashboardEarningsHighlights;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

/// <summary>
/// The personalized dashboard. Every section is computed over a selected source: the user's
/// portfolio by default, or one of their watchlists when <c>watchlistId</c> is supplied. An
/// unknown/unowned <c>watchlistId</c> → 404 (don't leak existence). Earnings now; movers,
/// insider, 13F to follow under the same pattern.
/// </summary>
[ApiController]
[Authorize]
[Route("dashboard")]
public class DashboardController(ISender sender) : ControllerBase
{
    private const int DefaultEarningsPageSize = 20;
    private const int MaxEarningsPageSize = 100;

    [HttpGet("earnings")]
    public async Task<IActionResult> GetEarnings(
        [FromQuery] Guid? watchlistId,
        [FromQuery] string[]? tickers,
        [FromQuery] int? page,
        [FromQuery] int? limit,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var effectivePage = page ?? 0;
        var effectiveLimit = limit ?? DefaultEarningsPageSize;

        if (effectivePage < 0)
            return BadRequest("'page' must be 0 or greater.");
        if (effectiveLimit < 1 || effectiveLimit > MaxEarningsPageSize)
            return BadRequest($"'limit' must be between 1 and {MaxEarningsPageSize}.");

        var result = await sender.Send(
            new GetDashboardEarningsQuery(userId, watchlistId, tickers, effectivePage, effectiveLimit), ct);

        return result.SourceFound ? Ok(result.Page) : NotFound();
    }

    [HttpGet("earnings/highlights")]
    public async Task<IActionResult> GetEarningsHighlights(
        [FromQuery] Guid? watchlistId, [FromQuery] int? limit, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new GetDashboardEarningsHighlightsQuery(userId, watchlistId, limit ?? 5), ct);

        return result.SourceFound ? Ok(result.Items) : NotFound();
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}
