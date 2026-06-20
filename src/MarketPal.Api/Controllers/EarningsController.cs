using System.Security.Claims;
using MarketPal.Application.Ai.Commands.GetOrGenerateEarningsSummary;
using MarketPal.Application.Ai.Queries.GetEarningsSummary;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Authorize]
[Route("earnings")]
public class EarningsController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Unlock (and, on first request across all users, generate) the AI summary for one earnings
    /// event. Charges tokens unless the caller already unlocked it. Returns the summary content.
    /// </summary>
    [HttpPost("summary")]
    public async Task<IActionResult> GenerateSummary([FromBody] EarningsSummaryRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new GetOrGenerateEarningsSummaryCommand(userId, body.StockId, body.Date), ct);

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
    /// Free read of an earnings summary the caller has already unlocked. 404 if it doesn't exist
    /// or the caller hasn't unlocked it (FE then offers the POST unlock).
    /// </summary>
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(
        [FromQuery] Guid stockId, [FromQuery] DateOnly date, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetEarningsSummaryQuery(userId, stockId, date), ct);
        return result is null ? NotFound() : Ok(result);
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}

public record EarningsSummaryRequest(Guid StockId, DateOnly Date);
