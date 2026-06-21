using System.Security.Claims;
using MarketPal.Application.Ai.Commands.GetOrGenerateEarningsSummary;
using MarketPal.Application.Ai.Queries.GetEarningsSummary;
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
    public async Task<IActionResult> GetEarningsSummary(Guid earningsId, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetEarningsSummaryQuery(userId, earningsId), ct);
        return result is null ? NotFound() : Ok(result);
    }

    // ── ────────────────────────────────────────────────────────────────────

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}
