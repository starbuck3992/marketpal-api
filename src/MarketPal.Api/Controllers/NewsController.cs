using MarketPal.Application.News.Queries.GetStockNews;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Route("stocks/{ticker}")]
public class NewsController(ISender sender) : ControllerBase
{
    private const int DefaultLimit = 20;

    [HttpGet("news")]
    public async Task<IActionResult> GetStockNews(
        string ticker, [FromQuery] int? limit, [FromQuery] int? page, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetStockNewsQuery(ticker, limit ?? DefaultLimit, page ?? 0), ct);
        if (!result.StockFound) return NotFound();
        return Ok(result.Data);
    }
}
