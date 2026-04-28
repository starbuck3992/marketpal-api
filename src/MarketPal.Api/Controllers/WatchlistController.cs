using System.Security.Claims;
using MarketPal.Application.Watchlist.Commands.AddStocksToWatchlist;
using MarketPal.Application.Watchlist.Commands.CreateWatchlist;
using MarketPal.Application.Watchlist.Commands.DeleteWatchlist;
using MarketPal.Application.Watchlist.Commands.RemoveStocksFromWatchlist;
using MarketPal.Application.Watchlist.Commands.RenameWatchlist;
using MarketPal.Application.Watchlist.Commands.ToggleFavoriteStock;
using MarketPal.Application.Watchlist.Queries.GetFavoriteStocks;
using MarketPal.Application.Watchlist.Queries.GetWatchlists;
using MarketPal.Application.Watchlist.Queries.GetWatchlistsContainingTicker;
using MarketPal.Application.Watchlist.Queries.GetWatchlistStocks;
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
    // ────────────────────────────────────────────────────────────
    // Watchlists CRUD
    // ────────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetWatchlistsQuery(userId), ct);
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] WatchlistNameRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new CreateWatchlistCommand(userId, body.Name ?? string.Empty), ct);

        return result.Outcome switch
        {
            CreateWatchlistOutcome.Created => Created(string.Empty, new { id = result.WatchlistId }),
            CreateWatchlistOutcome.InvalidName => BadRequest("Name is required and must be 1-50 characters."),
            CreateWatchlistOutcome.DuplicateName => Conflict("You already have a watchlist with this name."),
            _ => StatusCode(500)
        };
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Rename(Guid id, [FromBody] WatchlistNameRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new RenameWatchlistCommand(userId, id, body.Name ?? string.Empty), ct);

        return result.Outcome switch
        {
            RenameWatchlistOutcome.Renamed => NoContent(),
            RenameWatchlistOutcome.NotFound => NotFound(),
            RenameWatchlistOutcome.InvalidName => BadRequest("Name is required and must be 1-50 characters."),
            RenameWatchlistOutcome.DuplicateName => Conflict("You already have a watchlist with this name."),
            _ => StatusCode(500)
        };
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new DeleteWatchlistCommand(userId, id), ct);
        return result.Deleted ? NoContent() : NotFound();
    }

    // ────────────────────────────────────────────────────────────
    // Watchlist stocks
    // ────────────────────────────────────────────────────────────

    [HttpGet("{id:guid}/stocks")]
    public async Task<IActionResult> GetStocks(Guid id, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetWatchlistStocksQuery(userId, id), ct);
        if (!result.WatchlistFound) return NotFound();
        return Ok(result.Tickers);
    }

    [HttpPost("{id:guid}/stocks")]
    public async Task<IActionResult> AddStocks(Guid id, [FromBody] TickersRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new AddStocksToWatchlistCommand(userId, id, body.Tickers ?? []), ct);

        if (!result.WatchlistFound) return NotFound();
        return Ok(new { result.AddedCount, result.NotFoundTickers });
    }

    [HttpDelete("{id:guid}/stocks")]
    public async Task<IActionResult> RemoveStocks(Guid id, [FromBody] TickersRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new RemoveStocksFromWatchlistCommand(userId, id, body.Tickers ?? []), ct);

        if (!result.WatchlistFound) return NotFound();
        return Ok(new { result.RemovedCount });
    }

    /// <summary>
    /// Returns the user's watchlists that contain <paramref name="ticker"/>.
    /// Empty array if the ticker is not in any watchlist.
    /// </summary>
    [HttpGet("contains/{ticker}")]
    public async Task<IActionResult> GetWatchlistsContaining(string ticker, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetWatchlistsContainingTickerQuery(userId, ticker), ct);
        return Ok(result);
    }

    // ────────────────────────────────────────────────────────────
    // Favorite stocks (legacy — to be removed once FE migrates to watchlists)
    // ────────────────────────────────────────────────────────────

    [HttpPost("favorite/{ticker}")]
    public async Task<IActionResult> ToggleFavorite(string ticker, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new ToggleFavoriteStockCommand(userId, ticker), ct);
        if (!result.StockFound) return NotFound();

        return Ok(new { isFavorite = result.IsFavorite });
    }

    [HttpGet("favorite/{ticker}")]
    public async Task<IActionResult> IsFavorite(string ticker, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new IsFavoriteStockQuery(userId, ticker), ct);
        if (!result.StockFound) return NotFound();

        return Ok(new { isFavorite = result.IsFavorite });
    }

    [HttpGet("favorites")]
    public async Task<IActionResult> GetFavorites(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var tickers = await sender.Send(new GetFavoriteStocksQuery(userId), ct);
        return Ok(tickers);
    }

    // ────────────────────────────────────────────────────────────

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}

public record WatchlistNameRequest(string? Name);
public record TickersRequest(List<string>? Tickers);
