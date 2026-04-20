using System.Security.Claims;
using MarketPal.Application.Watchlist.Commands.ToggleFavoriteStock;
using MarketPal.Application.Watchlist.Queries.GetFavoriteStocks;
using MarketPal.Application.Watchlist.Queries.IsFavoriteStock;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Authorize]
[Route("watchlist")]
public class WatchlistController(ISender sender) : ControllerBase
{
    [HttpPost("favorite/{ticker}")]
    public async Task<IActionResult> ToggleFavorite(string ticker, CancellationToken ct)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var result = await sender.Send(new ToggleFavoriteStockCommand(userId, ticker), ct);
        if (!result.StockFound) return NotFound();

        return Ok(new { isFavorite = result.IsFavorite });
    }

    [HttpGet("favorite/{ticker}")]
    public async Task<IActionResult> IsFavorite(string ticker, CancellationToken ct)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var result = await sender.Send(new IsFavoriteStockQuery(userId, ticker), ct);
        if (!result.StockFound) return NotFound();

        return Ok(new { isFavorite = result.IsFavorite });
    }

    [HttpGet("favorites")]
    public async Task<IActionResult> GetFavorites(CancellationToken ct)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var tickers = await sender.Send(new GetFavoriteStocksQuery(userId), ct);
        return Ok(tickers);
    }
}
