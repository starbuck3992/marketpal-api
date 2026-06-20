using System.Security.Claims;
using MarketPal.Application.Portfolio.Commands.AddStocksToPortfolio;
using MarketPal.Application.Portfolio.Commands.RemoveStocksFromPortfolio;
using MarketPal.Application.Portfolio.Queries.GetPortfolio;
using MarketPal.Application.Portfolio.Queries.GetPortfolioEarnings;
using MarketPal.Application.Portfolio.Queries.GetPortfolioEarningsHighlights;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Authorize]
[Route("portfolio")]
public class PortfolioController(ISender sender) : ControllerBase
{
    private const int DefaultEarningsPageSize = 20;
    private const int MaxEarningsPageSize = 100;

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetPortfolioQuery(userId), ct);
        return Ok(result);
    }

    [HttpPost("stocks")]
    public async Task<IActionResult> AddStocks([FromBody] PortfolioTickersRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new AddStocksToPortfolioCommand(userId, body.Tickers ?? []), ct);

        return Ok(new { result.AddedCount, result.NotFoundTickers });
    }

    [HttpDelete("stocks")]
    public async Task<IActionResult> RemoveStocks([FromBody] PortfolioTickersRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new RemoveStocksFromPortfolioCommand(userId, body.Tickers ?? []), ct);

        return Ok(new { result.RemovedCount });
    }

    // ────────────────────────────────────────────────────────────
    // Earnings (portfolio-relevant)
    // ────────────────────────────────────────────────────────────

    [HttpGet("earnings")]
    public async Task<IActionResult> GetEarnings(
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
            new GetPortfolioEarningsQuery(userId, tickers, effectivePage, effectiveLimit), ct);
        return Ok(result);
    }

    [HttpGet("earnings/highlights")]
    public async Task<IActionResult> GetEarningsHighlights([FromQuery] int? limit, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetPortfolioEarningsHighlightsQuery(userId, limit ?? 5), ct);
        return Ok(result);
    }

    // ────────────────────────────────────────────────────────────

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}

public record PortfolioTickersRequest(List<string>? Tickers);
