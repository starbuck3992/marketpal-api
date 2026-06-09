using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Watchlist.Dtos;
using MarketPal.Domain.Watchlist;
using MediatR;

namespace MarketPal.Application.Watchlist.Commands.UpdateWatchlistStock;

public class UpdateWatchlistStockHandler(IWatchlistRepository watchlistRepository)
    : IRequestHandler<UpdateWatchlistStockCommand, UpdateWatchlistStockResult>
{
    private const int MaxNoteLength = 1000;

    public async Task<UpdateWatchlistStockResult> Handle(UpdateWatchlistStockCommand request, CancellationToken ct)
    {
        // Ownership — 404 (not 403) so we don't leak existence to non-owners.
        var watchlist = await watchlistRepository.GetByIdForUserAsync(request.WatchlistId, request.UserId, ct);
        if (watchlist is null)
            return new UpdateWatchlistStockResult(UpdateWatchlistStockOutcome.WatchlistNotFound);

        var watchlistStock = await watchlistRepository.GetWatchlistStockAsync(request.WatchlistId, request.StockId, ct);
        if (watchlistStock is null)
            return new UpdateWatchlistStockResult(UpdateWatchlistStockOutcome.StockNotInWatchlist);

        // Validate targets — negative prices are nonsensical.
        if (request.SellTarget is < 0 || request.BuyTarget is < 0)
            return new UpdateWatchlistStockResult(
                UpdateWatchlistStockOutcome.InvalidInput, Error: "Targets must be zero or positive.");

        // Validate note length (DB also caps at 1000, but fail clean with a 400).
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (note is { Length: > MaxNoteLength })
            return new UpdateWatchlistStockResult(
                UpdateWatchlistStockOutcome.InvalidInput, Error: $"Note must be at most {MaxNoteLength} characters.");

        // Parse reason — accept a string so we don't depend on JSON enum-converter config.
        WatchlistReason? reason = null;
        if (!string.IsNullOrWhiteSpace(request.Reason))
        {
            if (!Enum.TryParse<WatchlistReason>(request.Reason, ignoreCase: true, out var parsed))
                return new UpdateWatchlistStockResult(
                    UpdateWatchlistStockOutcome.InvalidInput,
                    Error: "Reason must be one of: Buy, Sell, Hold, Watch.");
            reason = parsed;
        }

        // Full replace of the editable fields.
        // The entity is fetched tracked (see GetWatchlistStockAsync), so mutating it and
        // calling SaveChanges is enough — EF emits the UPDATE without an explicit Update call.
        watchlistStock.SellTarget = request.SellTarget;
        watchlistStock.BuyTarget = request.BuyTarget;
        watchlistStock.Note = note;
        watchlistStock.Reason = reason;
        watchlistStock.UpdatedAt = DateTime.UtcNow;

        await watchlistRepository.SaveChangesAsync(ct);

        var dto = new WatchlistStockDto(
            watchlistStock.Stock.Ticker,
            watchlistStock.SellTarget,
            watchlistStock.BuyTarget,
            watchlistStock.Note,
            watchlistStock.Reason?.ToString());

        return new UpdateWatchlistStockResult(UpdateWatchlistStockOutcome.Updated, dto);
    }
}
