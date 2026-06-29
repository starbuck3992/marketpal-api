using MarketPal.Application.Dashboard.Dtos;
using MediatR;

namespace MarketPal.Application.Dashboard.Queries.GetDashboardInsider;

/// <summary>
/// Dashboard insider trades for the selected source — the user's portfolio when <paramref name="WatchlistId"/>
/// is null (default), otherwise that watchlist. Newest filing first, all history reachable via paging.
/// <paramref name="Tickers"/> optionally narrows within the source.
/// </summary>
public record GetDashboardInsiderQuery(Guid UserId, Guid? WatchlistId, string[]? Tickers, int Page, int Limit)
    : IRequest<GetDashboardInsiderResult>;

/// <summary><see cref="SourceFound"/> is false when a watchlistId was given that the user doesn't own.</summary>
public record GetDashboardInsiderResult(bool SourceFound, DashboardInsiderPageDto Page);
