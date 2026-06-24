using System.Security.Claims;
using MarketPal.Application.Watchlist.Commands.AddStocksToWatchlist;
using MarketPal.Application.Watchlist.Commands.CreateWatchlist;
using MarketPal.Application.Watchlist.Commands.DeleteWatchlist;
using MarketPal.Application.Watchlist.Commands.RemoveStocksFromWatchlist;
using MarketPal.Application.Watchlist.Commands.RenameWatchlist;
using MarketPal.Application.Watchlist.Commands.SetWatchlistAutoGenerateReport;
using MarketPal.Application.Watchlist.Commands.UpdateWatchlistStock;
using MarketPal.Application.Watchlist.Dtos;
using MarketPal.Application.Watchlist.Queries.GetWatchlists;
using MarketPal.Application.Watchlist.Queries.GetWatchlistsContainingTicker;
using MarketPal.Application.Watchlist.Queries.GetWatchlistStocks;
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
    [ProducesResponseType(typeof(List<WatchlistDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetWatchlistsQuery(userId), ct);
        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(CreateWatchlistResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] WatchlistNameRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new CreateWatchlistCommand(userId, body.Name ?? string.Empty), ct);

        return result.Outcome switch
        {
            CreateWatchlistOutcome.Created => Created(string.Empty, new CreateWatchlistResponse(result.WatchlistId)),
            CreateWatchlistOutcome.InvalidName => BadRequest("Name is required and must be 1-50 characters."),
            CreateWatchlistOutcome.DuplicateName => Conflict("You already have a watchlist with this name."),
            _ => StatusCode(500)
        };
    }

    [HttpPatch("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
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
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new DeleteWatchlistCommand(userId, id), ct);
        return result.Deleted ? NoContent() : NotFound();
    }

    [HttpPut("{id:guid}/auto-generate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetAutoGenerate(Guid id, [FromBody] AutoGenerateRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new SetWatchlistAutoGenerateReportCommand(userId, id, body.Enabled), ct);

        return result.Outcome switch
        {
            SetWatchlistAutoGenerateReportOutcome.Updated => NoContent(),
            SetWatchlistAutoGenerateReportOutcome.NotFound => NotFound(),
            _ => StatusCode(500)
        };
    }

    // ────────────────────────────────────────────────────────────
    // Watchlist stocks
    // ────────────────────────────────────────────────────────────

    [HttpGet("{id:guid}/stocks")]
    [ProducesResponseType(typeof(List<WatchlistStockDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStocks(Guid id, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetWatchlistStocksQuery(userId, id), ct);
        if (!result.WatchlistFound) return NotFound();
        return Ok(result.Stocks);
    }

    [HttpPost("{id:guid}/stocks")]
    [ProducesResponseType(typeof(AddStocksResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddStocks(Guid id, [FromBody] TickersRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new AddStocksToWatchlistCommand(userId, id, body.Tickers ?? []), ct);

        if (!result.WatchlistFound) return NotFound();
        return Ok(new AddStocksResponse(result.AddedCount, result.NotFoundTickers));
    }

    [HttpDelete("{id:guid}/stocks")]
    [ProducesResponseType(typeof(RemoveStocksResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveStocks(Guid id, [FromBody] TickersRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new RemoveStocksFromWatchlistCommand(userId, id, body.Tickers ?? []), ct);

        if (!result.WatchlistFound) return NotFound();
        return Ok(new RemoveStocksResponse(result.RemovedCount));
    }

    /// <summary>
    /// Replaces the editable metadata (sell/buy targets, note, reason) on a single
    /// watchlist stock. Send the complete desired state — a null field clears it.
    /// </summary>
    [HttpPut("{id:guid}/stocks/{stockId:guid}")]
    [ProducesResponseType(typeof(WatchlistStockDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStock(
        Guid id, Guid stockId, [FromBody] UpdateWatchlistStockRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new UpdateWatchlistStockCommand(
                userId, id, stockId, body.SellTarget, body.BuyTarget, body.Note, body.Reason), ct);

        return result.Outcome switch
        {
            UpdateWatchlistStockOutcome.Updated => Ok(result.Stock),
            UpdateWatchlistStockOutcome.WatchlistNotFound => NotFound(),
            UpdateWatchlistStockOutcome.StockNotInWatchlist => NotFound(),
            UpdateWatchlistStockOutcome.InvalidInput => BadRequest(result.Error),
            _ => StatusCode(500)
        };
    }

    /// <summary>
    /// Returns the user's watchlists that contain <paramref name="ticker"/>.
    /// Empty array if the ticker is not in any watchlist.
    /// </summary>
    [HttpGet("contains/{ticker}")]
    [ProducesResponseType(typeof(List<WatchlistDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetWatchlistsContaining(string ticker, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetWatchlistsContainingTickerQuery(userId, ticker), ct);
        return Ok(result);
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
public record AutoGenerateRequest(bool Enabled);
public record UpdateWatchlistStockRequest(decimal? SellTarget, decimal? BuyTarget, string? Note, string? Reason);

public record CreateWatchlistResponse(Guid? Id);
public record AddStocksResponse(int AddedCount, List<string> NotFoundTickers);
public record RemoveStocksResponse(int RemovedCount);
