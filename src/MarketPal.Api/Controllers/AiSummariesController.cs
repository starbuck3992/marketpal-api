using System.Security.Claims;
using MarketPal.Application.Ai.Commands.GetOrGenerateEarningsSummary;
using MarketPal.Application.Ai.Commands.GetOrGenerateInsiderSummary;
using MarketPal.Application.Ai.Dtos;
using MarketPal.Application.Ai.Queries.GetEarningsSummary;
using MarketPal.Application.Ai.Queries.GetInsiderSummary;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

/// <summary>
/// AI summaries for the per-event sections (earnings now; insider, 13F, … later). One controller,
/// one endpoint pair per section — each section keeps its own route so it can diverge (different
/// params, validation) without disturbing the others. Every summary is generated once, cached
/// globally, and unlocked per user for tokens. Each section is addressed by its source row id.
///
/// Note: this is distinct from <c>ReportsController</c>, which serves personalized, per-user
/// watchlist reports (a different storage + billing model — not a shared/unlock cache).
/// </summary>
[ApiController]
[Authorize]
[Route("ai")]
public class AiSummariesController(ISender sender) : ControllerBase
{
    // ── Earnings ──────────────────────────────────────────────────────────

    /// <summary>
    /// Unlock (and, on the first request across all users, generate) the AI summary for an earnings
    /// event. Charges tokens unless the caller already unlocked it. `earningsId` is the earnings
    /// row id from the portfolio earnings list — use a freshly-fetched id.
    /// </summary>
    [HttpPost("earnings/{earningsId:guid}/summary")]
    [ProducesResponseType(typeof(EarningsSummaryContentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status402PaymentRequired)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GenerateEarningsSummary(Guid earningsId, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetOrGenerateEarningsSummaryCommand(userId, earningsId), ct);

        return result.Outcome switch
        {
            GetOrGenerateEarningsSummaryOutcome.Generated => Ok(result.Summary),
            GetOrGenerateEarningsSummaryOutcome.Unlocked => Ok(result.Summary),
            GetOrGenerateEarningsSummaryOutcome.AlreadyUnlocked => Ok(result.Summary),
            GetOrGenerateEarningsSummaryOutcome.NotFound => NotFound(),
            GetOrGenerateEarningsSummaryOutcome.InsufficientTokens =>
                StatusCode(StatusCodes.Status402PaymentRequired,
                    new { balance = result.CurrentBalance, required = result.RequiredAmount }),
            _ => StatusCode(500)
        };
    }

    /// <summary>
    /// Free read of an earnings summary the caller has already unlocked. 404 if it doesn't exist or
    /// the caller hasn't unlocked it (FE then offers the POST to unlock).
    /// </summary>
    [HttpGet("earnings/{earningsId:guid}/summary")]
    [ProducesResponseType(typeof(EarningsSummaryContentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEarningsSummary(Guid earningsId, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetEarningsSummaryQuery(userId, earningsId), ct);
        return result is null ? NotFound() : Ok(result);
    }

    // ── Insider ───────────────────────────────────────────────────────────

    /// <summary>
    /// Unlock (and, on the first request across all users, generate) the AI summary for a stock's
    /// insider activity in the 90 days up to this trade's transaction date. Charges tokens unless the
    /// caller already unlocked it. `insiderTradeId` is the insider trade row id from the dashboard
    /// insider list — use a freshly-fetched id. All same-day trades for the stock share one summary.
    /// </summary>
    [HttpPost("insider/{insiderTradeId:guid}/summary")]
    [ProducesResponseType(typeof(InsiderSummaryContentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status402PaymentRequired)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GenerateInsiderSummary(Guid insiderTradeId, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetOrGenerateInsiderSummaryCommand(userId, insiderTradeId), ct);

        return result.Outcome switch
        {
            GetOrGenerateInsiderSummaryOutcome.Generated => Ok(result.Summary),
            GetOrGenerateInsiderSummaryOutcome.Unlocked => Ok(result.Summary),
            GetOrGenerateInsiderSummaryOutcome.AlreadyUnlocked => Ok(result.Summary),
            GetOrGenerateInsiderSummaryOutcome.NotFound => NotFound(),
            GetOrGenerateInsiderSummaryOutcome.InsufficientTokens =>
                StatusCode(StatusCodes.Status402PaymentRequired,
                    new { balance = result.CurrentBalance, required = result.RequiredAmount }),
            _ => StatusCode(500)
        };
    }

    /// <summary>
    /// Free read of an insider-activity summary the caller has already unlocked. 404 if it doesn't
    /// exist or the caller hasn't unlocked it (FE then offers the POST to unlock).
    /// </summary>
    [HttpGet("insider/{insiderTradeId:guid}/summary")]
    [ProducesResponseType(typeof(InsiderSummaryContentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInsiderSummary(Guid insiderTradeId, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetInsiderSummaryQuery(userId, insiderTradeId), ct);
        return result is null ? NotFound() : Ok(result);
    }

    // ── ────────────────────────────────────────────────────────────────────

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}
