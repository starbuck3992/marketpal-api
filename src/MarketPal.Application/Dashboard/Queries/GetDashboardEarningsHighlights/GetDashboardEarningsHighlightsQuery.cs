using MarketPal.Application.Dashboard.Dtos;
using MediatR;

namespace MarketPal.Application.Dashboard.Queries.GetDashboardEarningsHighlights;

/// <summary>
/// The most recent reported earnings for the dashboard source (portfolio when
/// <paramref name="WatchlistId"/> is null, else that watchlist) — slim items for the dashboard strip.
/// </summary>
public record GetDashboardEarningsHighlightsQuery(Guid UserId, Guid? WatchlistId, int Limit = 5)
    : IRequest<GetDashboardEarningsHighlightsResult>;

/// <summary><see cref="SourceFound"/> is false when a watchlistId was given that the user doesn't own.</summary>
public record GetDashboardEarningsHighlightsResult(bool SourceFound, List<DashboardEarningsItemDto> Items);
