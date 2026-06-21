using MarketPal.Application.Dashboard.Dtos;
using MediatR;

namespace MarketPal.Application.Dashboard.Queries.GetDashboardEarnings;

/// <summary>
/// Dashboard earnings for the selected source — the user's portfolio when <paramref name="WatchlistId"/>
/// is null (default), otherwise that watchlist. Newest first, up to +14 days ahead, all past history
/// reachable via paging. <paramref name="Tickers"/> optionally narrows within the source.
/// </summary>
public record GetDashboardEarningsQuery(Guid UserId, Guid? WatchlistId, string[]? Tickers, int Page, int Limit)
    : IRequest<GetDashboardEarningsResult>;

/// <summary><see cref="SourceFound"/> is false when a watchlistId was given that the user doesn't own.</summary>
public record GetDashboardEarningsResult(bool SourceFound, DashboardEarningsPageDto Page);
