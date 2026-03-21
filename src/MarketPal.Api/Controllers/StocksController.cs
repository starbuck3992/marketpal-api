using MarketPal.Application.Common.Models;
using MarketPal.Application.Market.Queries.GetStockByTicker;
using MarketPal.Application.Market.Queries.SearchStocks;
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

    [HttpGet("{ticker}")]
    public async Task<ActionResult<StockDetailDto>> GetByTicker(string ticker, CancellationToken ct)
    {
        var result = await sender.Send(new GetStockByTickerQuery(ticker), ct);
        return result is null ? NotFound() : Ok(result);
    }
}
