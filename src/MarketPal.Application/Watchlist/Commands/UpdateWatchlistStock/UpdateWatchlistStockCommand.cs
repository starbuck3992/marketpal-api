using MarketPal.Application.Watchlist.Dtos;
using MediatR;

namespace MarketPal.Application.Watchlist.Commands.UpdateWatchlistStock;

/// <summary>
/// Full replace of a watchlist stock's editable metadata. The caller sends the complete
/// desired state of all four fields; a null value clears that field. <see cref="Reason"/>
/// arrives as a string and is parsed to <see cref="MarketPal.Domain.Watchlist.WatchlistReason"/>.
/// </summary>
public record UpdateWatchlistStockCommand(
    Guid UserId,
    Guid WatchlistId,
    Guid StockId,
    decimal? SellTarget,
    decimal? BuyTarget,
    string? Note,
    string? Reason) : IRequest<UpdateWatchlistStockResult>;

public enum UpdateWatchlistStockOutcome
{
    Updated,
    WatchlistNotFound,
    StockNotInWatchlist,
    InvalidInput
}

public record UpdateWatchlistStockResult(
    UpdateWatchlistStockOutcome Outcome,
    WatchlistStockDto? Stock = null,
    string? Error = null);
