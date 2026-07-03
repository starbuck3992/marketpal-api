using System.Security.Claims;
using MarketPal.Application.Common;
using MarketPal.Application.Dashboard.Commands.MarkDashboardItemsRead;
using MarketPal.Application.Dashboard.Commands.UnmarkDashboardItemsRead;
using MarketPal.Application.Dashboard.Dtos;
using MarketPal.Application.Dashboard.Queries.GetDashboardEarnings;
using MarketPal.Application.Dashboard.Queries.GetDashboardEarningsHighlights;
using MarketPal.Application.Dashboard.Queries.GetDashboardFilingsHighlights;
using MarketPal.Application.Dashboard.Queries.GetDashboardInsider;
using MarketPal.Application.Dashboard.Queries.GetDashboardInsiderHighlights;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

/// <summary>
/// The personalized dashboard. Every section is computed over a selected source: the user's
/// portfolio by default, or one of their watchlists when <c>watchlistId</c> is supplied. An
/// unknown/unowned <c>watchlistId</c> → 404 (don't leak existence). Earnings + insider now; movers,
/// 13F to follow under the same pattern.
/// </summary>
[ApiController]
[Authorize]
[Route("dashboard")]
public class DashboardController(ISender sender) : ControllerBase
{
    private const int DefaultEarningsPageSize = 20;
    private const int MaxEarningsPageSize = 100;
    private const int DefaultInsiderPageSize = 20;
    private const int MaxInsiderPageSize = 100;
    private const int MaxReadIds = 500; // generously covers "mark all visible" (pages are capped at 100)

    [HttpGet("earnings")]
    [ProducesResponseType(typeof(DashboardEarningsPageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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
    [ProducesResponseType(typeof(List<DashboardEarningsItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEarningsHighlights(
        [FromQuery] Guid? watchlistId, [FromQuery] int? limit, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new GetDashboardEarningsHighlightsQuery(userId, watchlistId, limit ?? 5), ct);

        return result.SourceFound ? Ok(result.Items) : NotFound();
    }

    /// <summary>Mark earnings rows as read for the current user (idempotent). Body: the row ids to mark.</summary>
    [HttpPost("earnings/read")]
    [ProducesResponseType(typeof(DashboardReadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MarkEarningsRead([FromBody] DashboardReadRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (body.Ids is { Count: > MaxReadIds })
            return BadRequest($"'ids' must contain at most {MaxReadIds} items.");

        var result = await sender.Send(
            new MarkDashboardItemsReadCommand(userId, DashboardItemTypes.Earnings, body.Ids ?? []), ct);

        return Ok(new DashboardReadResponse(result.MarkedCount));
    }

    /// <summary>Clear the read marker on earnings rows (mark-as-unread). Body: the row ids to clear.</summary>
    [HttpDelete("earnings/read")]
    [ProducesResponseType(typeof(DashboardReadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UnmarkEarningsRead([FromBody] DashboardReadRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (body.Ids is { Count: > MaxReadIds })
            return BadRequest($"'ids' must contain at most {MaxReadIds} items.");

        var result = await sender.Send(
            new UnmarkDashboardItemsReadCommand(userId, DashboardItemTypes.Earnings, body.Ids ?? []), ct);

        return Ok(new DashboardReadResponse(result.UnmarkedCount));
    }

    [HttpGet("insider")]
    [ProducesResponseType(typeof(DashboardInsiderPageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInsider(
        [FromQuery] Guid? watchlistId,
        [FromQuery] string[]? tickers,
        [FromQuery] int? page,
        [FromQuery] int? limit,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var effectivePage = page ?? 0;
        var effectiveLimit = limit ?? DefaultInsiderPageSize;

        if (effectivePage < 0)
            return BadRequest("'page' must be 0 or greater.");
        if (effectiveLimit < 1 || effectiveLimit > MaxInsiderPageSize)
            return BadRequest($"'limit' must be between 1 and {MaxInsiderPageSize}.");

        var result = await sender.Send(
            new GetDashboardInsiderQuery(userId, watchlistId, tickers, effectivePage, effectiveLimit), ct);

        return result.SourceFound ? Ok(result.Page) : NotFound();
    }

    [HttpGet("insider/highlights")]
    [ProducesResponseType(typeof(List<DashboardInsiderItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInsiderHighlights(
        [FromQuery] Guid? watchlistId, [FromQuery] int? limit, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new GetDashboardInsiderHighlightsQuery(userId, watchlistId, limit ?? 5), ct);

        return result.SourceFound ? Ok(result.Items) : NotFound();
    }

    /// <summary>Mark insider trades as read for the current user (idempotent). Body: the row ids to mark.</summary>
    [HttpPost("insider/read")]
    [ProducesResponseType(typeof(DashboardReadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MarkInsiderRead([FromBody] DashboardReadRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (body.Ids is { Count: > MaxReadIds })
            return BadRequest($"'ids' must contain at most {MaxReadIds} items.");

        var result = await sender.Send(
            new MarkDashboardItemsReadCommand(userId, DashboardItemTypes.Insider, body.Ids ?? []), ct);

        return Ok(new DashboardReadResponse(result.MarkedCount));
    }

    /// <summary>Clear the read marker on insider trades (mark-as-unread). Body: the row ids to clear.</summary>
    [HttpDelete("insider/read")]
    [ProducesResponseType(typeof(DashboardReadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UnmarkInsiderRead([FromBody] DashboardReadRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (body.Ids is { Count: > MaxReadIds })
            return BadRequest($"'ids' must contain at most {MaxReadIds} items.");

        var result = await sender.Send(
            new UnmarkDashboardItemsReadCommand(userId, DashboardItemTypes.Insider, body.Ids ?? []), ct);

        return Ok(new DashboardReadResponse(result.UnmarkedCount));
    }

    /// <summary>
    /// Recent 13F filings by the curated investors ("X just filed"). Global — not scoped to a
    /// portfolio/watchlist; only the read markers are per-user.
    /// </summary>
    [HttpGet("filings/highlights")]
    [ProducesResponseType(typeof(List<DashboardFilingItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFilingsHighlights([FromQuery] int? limit, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var items = await sender.Send(new GetDashboardFilingsHighlightsQuery(userId, limit ?? 5), ct);
        return Ok(items);
    }

    /// <summary>Mark filings as read for the current user (idempotent). Body: the filing row ids.</summary>
    [HttpPost("filings/read")]
    [ProducesResponseType(typeof(DashboardReadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MarkFilingsRead([FromBody] DashboardReadRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (body.Ids is { Count: > MaxReadIds })
            return BadRequest($"'ids' must contain at most {MaxReadIds} items.");

        var result = await sender.Send(
            new MarkDashboardItemsReadCommand(userId, DashboardItemTypes.Filing, body.Ids ?? []), ct);

        return Ok(new DashboardReadResponse(result.MarkedCount));
    }

    /// <summary>Clear the read marker on filings (mark-as-unread). Body: the filing row ids.</summary>
    [HttpDelete("filings/read")]
    [ProducesResponseType(typeof(DashboardReadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UnmarkFilingsRead([FromBody] DashboardReadRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (body.Ids is { Count: > MaxReadIds })
            return BadRequest($"'ids' must contain at most {MaxReadIds} items.");

        var result = await sender.Send(
            new UnmarkDashboardItemsReadCommand(userId, DashboardItemTypes.Filing, body.Ids ?? []), ct);

        return Ok(new DashboardReadResponse(result.UnmarkedCount));
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}

/// <summary>The dashboard row ids to (un)mark as read — earnings row ids or insider trade row ids.</summary>
public record DashboardReadRequest(List<Guid>? Ids);

/// <summary><see cref="Count"/> = rows newly marked (POST) or markers removed (DELETE).</summary>
public record DashboardReadResponse(int Count);
