using System.Security.Claims;
using MarketPal.Application.Reports.Commands.GenerateWatchlistReport;
using MarketPal.Application.Reports.Dtos;
using MarketPal.Application.Reports.Queries.GetReport;
using MarketPal.Application.Reports.Queries.GetWatchlistReports;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Authorize]
[Route("reports")]
public class ReportsController(ISender sender) : ControllerBase
{
    [HttpPost("watchlist/{watchlistId:guid}/weekly")]
    [ProducesResponseType(typeof(WatchlistReportResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(WatchlistReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status402PaymentRequired)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GenerateWatchlistWeekly(Guid watchlistId, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new GenerateWatchlistReportCommand(userId, watchlistId), ct);

        return result.Outcome switch
        {
            GenerateWatchlistReportOutcome.Generated =>
                Created(string.Empty, new WatchlistReportResponse(result.ReportId, result.Report)),
            GenerateWatchlistReportOutcome.AlreadyExists =>
                Ok(new WatchlistReportResponse(result.ReportId, result.Report)),
            GenerateWatchlistReportOutcome.WatchlistNotFound => NotFound(),
            GenerateWatchlistReportOutcome.EmptyWatchlist =>
                BadRequest("Watchlist has no stocks. Add stocks before generating a report."),
            GenerateWatchlistReportOutcome.InsufficientTokens =>
                StatusCode(StatusCodes.Status402PaymentRequired,
                    new InsufficientTokensResponse(result.CurrentBalance, result.RequiredAmount)),
            _ => StatusCode(500)
        };
    }

    [HttpGet("watchlist/{watchlistId:guid}")]
    [ProducesResponseType(typeof(List<ReportSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListByWatchlist(Guid watchlistId, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var summaries = await sender.Send(new GetWatchlistReportsQuery(userId, watchlistId), ct);
        return Ok(summaries);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ReportContentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetReportQuery(userId, id), ct);
        if (!result.Found) return NotFound();
        return Ok(new ReportContentResponse(result.Type, result.Content));
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}

public record WatchlistReportResponse(Guid? Id, WatchlistWeeklyReportDto? Report);

public record InsufficientTokensResponse(int? Balance, int? Required);

public record ReportContentResponse(string? Type, object? Content);
