using System.Security.Claims;
using MarketPal.Application.Common.Models;
using MarketPal.Application.Market.Queries.GetStockByTicker;
using MarketPal.Application.Market.Queries.GetStocksByTickers;
using MarketPal.Application.Market.Queries.SearchStocks;
using MarketPal.Application.Investors.Dtos;
using MarketPal.Application.Investors.Queries.GetStockAllInstitutionsHistory;
using MarketPal.Application.Investors.Queries.GetStockAllInvestors;
using MarketPal.Application.Investors.Queries.GetStockInvestors;
using MarketPal.Application.Investors.Queries.GetStockInvestorsHistory;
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

    /// <summary>
    /// ALL institutional holders (reverse 13F view, latest quarter), paged by position value.
    /// First request per (stock, quarter) lazily imports from FMP; curated investors carry
    /// <c>isTracked</c> + linking fields so the FE can pin them first.
    /// </summary>
    [HttpGet("{ticker}/investors/all")]
    [ProducesResponseType(typeof(StockAllInvestorsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockAllInvestorsDto>> GetAllInvestors(
        string ticker, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetStockAllInvestorsQuery(ticker, page ?? 1, pageSize ?? 50), ct);
        if (!result.StockFound) return NotFound();
        return Ok(result.Data);
    }

    [HttpGet("{ticker}/investors/history")]
    [ProducesResponseType(typeof(StockInvestorsHistoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockInvestorsHistoryDto>> GetInvestorsHistory(
        string ticker, CancellationToken ct)
    {
        var result = await sender.Send(new GetStockInvestorsHistoryQuery(ticker), ct);
        if (result is null) return NotFound();
        return Ok(result);
    }

    /// <summary>
    /// ALL-institutions ownership trend (from FMP's per-quarter positions-summary aggregate),
    /// not just the tracked/featured filers. First request per stock lazily backfills the last
    /// 20 quarters of summaries (~1 FMP call/quarter), throttled per stock via StockImportState.
    /// Same shape as /investors/history. 404 unknown ticker.
    /// </summary>
    [HttpGet("{ticker}/investors/history/all")]
    [ProducesResponseType(typeof(StockInvestorsHistoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockInvestorsHistoryDto>> GetAllInstitutionsHistory(
        string ticker, CancellationToken ct)
    {
        var result = await sender.Send(new GetStockAllInstitutionsHistoryQuery(ticker), ct);
        if (result is null) return NotFound();
        return Ok(result);
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}
