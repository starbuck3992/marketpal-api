using System.Security.Claims;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Models;
using MarketPal.Application.Market.Queries.GetStockByTicker;
using MarketPal.Application.Market.Queries.GetStocksByTickers;
using MarketPal.Application.Market.Queries.SearchStocks;
using MarketPal.Application.Notable.Dtos;
using MarketPal.Application.Notable.Queries.GetStockNotableInvestors;
using MarketPal.Application.Usage.Commands.RecordUsageEvent;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Authorize]
[Route("stocks")]
public class StocksController(ISender sender) : ControllerBase
{
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string query, CancellationToken ct)
    {
        var result = await sender.Send(new SearchStocksQuery(query), ct);
        return Ok(result);
    }

    /// <summary>
    /// Multi-ticker lightweight summary, comma-separated tickers in the query string,
    /// e.g. <c>/stocks?tickers=AAPL,MSFT,GOOGL</c>.
    /// Returns an array of <see cref="StockSummaryDto"/> (always); empty when no
    /// tickers match. No translation, no heavy profile fields — built for list views.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<StockSummaryDto>>> GetByTickers(
        [FromQuery] string[] tickers, CancellationToken ct)
    {
        var result = await sender.Send(new GetStocksByTickersQuery(tickers), ct);
        return Ok(result);
    }

    [HttpGet("{ticker}")]
    public async Task<ActionResult<StockDetailDto>> GetByTicker(string ticker, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetStockByTickerQuery(ticker), ct);
        if (result is null) return NotFound();

        await sender.Send(new RecordUsageEventCommand(userId, UsageTypes.GetStockById, result.Id), ct);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("{ticker}/notable-investors")]
    public async Task<ActionResult<StockNotableInvestorsDto>> GetNotableInvestors(
        string ticker, CancellationToken ct)
    {
        var result = await sender.Send(new GetStockNotableInvestorsQuery(ticker), ct);
        if (result is null) return NotFound();
        return Ok(result);
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}
