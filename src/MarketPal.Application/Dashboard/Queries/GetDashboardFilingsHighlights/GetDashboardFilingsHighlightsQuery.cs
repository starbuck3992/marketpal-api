using MarketPal.Application.Dashboard.Dtos;
using MediatR;

namespace MarketPal.Application.Dashboard.Queries.GetDashboardFilingsHighlights;

/// <summary>
/// Most recent 13F filings by the curated investors — the "X just filed" strip.
/// Not source-scoped (portfolio/watchlist): filings are events of the curated set,
/// identical for every user; only the read markers are per-user.
/// </summary>
public record GetDashboardFilingsHighlightsQuery(Guid UserId, int Limit = 5)
    : IRequest<List<DashboardFilingItemDto>>;
