using System.Security.Claims;
using MarketPal.Application.Common.Models;
using MarketPal.Application.Market.Queries.GetStockByTicker;
using MarketPal.Application.Market.Queries.GetStocksByTickers;
using MarketPal.Application.Market.Queries.SearchStocks;
using MarketPal.Application.Investors.Dtos;
using MarketPal.Application.Investors.Queries.GetStockInvestors;
using MarketPal.Application.Notable.Dtos;
using MarketPal.Application.Notable.Queries.GetStockNotableInvestors;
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
    [ProducesResponseType(typeof(List<StockSearchResultDto>), StatusCodes.Status200OK)]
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
    [ProducesResponseType(typeof(List<StockSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<StockSummaryDto>>> GetByTickers(
        [FromQuery] string[] tickers, CancellationToken ct)
    {
        var result = await sender.Send(new GetStocksByTickersQuery(tickers), ct);
        return Ok(result);
    }

    [HttpGet("{ticker}")]
    [ProducesResponseType(typeof(StockDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockDetailDto>> GetByTicker(string ticker, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetStockByTickerQuery(ticker, userId), ct);
        if (result is null) return NotFound();

        return Ok(result);
    }

    [HttpGet("{ticker}/notable-investors")]
    [ProducesResponseType(typeof(StockNotableInvestorsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockNotableInvestorsDto>> GetNotableInvestors(
        string ticker, CancellationToken ct)
    {
        var result = await sender.Send(new GetStockNotableInvestorsQuery(ticker), ct);
        if (result is null) return NotFound();
        return Ok(result);
    }

    [HttpGet("{ticker}/investors")]
    [ProducesResponseType(typeof(StockInvestorsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockInvestorsDto>> GetInvestors(
        string ticker, CancellationToken ct)
    {
        var result = await sender.Send(new GetStockInvestorsQuery(ticker), ct);
        if (result is null) return NotFound();
        return Ok(result);
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}
