using MarketPal.Application.News.Queries.GetPressReleases;
using MarketPal.Application.News.Queries.GetStockNews;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Authorize]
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

    [HttpGet("press-releases")]
    public async Task<IActionResult> GetPressReleases(
        string ticker, [FromQuery] int? limit, [FromQuery] int? page, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetPressReleasesQuery(ticker, limit ?? DefaultLimit, page ?? 0), ct);
        if (!result.StockFound) return NotFound();
        return Ok(result.Data);
    }
}
