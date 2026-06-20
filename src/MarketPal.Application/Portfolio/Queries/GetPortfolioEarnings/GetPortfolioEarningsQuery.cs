using MarketPal.Application.Portfolio.Dtos;
using MediatR;

namespace MarketPal.Application.Portfolio.Queries.GetPortfolioEarnings;

/// <summary>
/// Portfolio earnings, newest first, up to +14 days ahead (upcoming) with all past history reachable
/// via paging. <paramref name="Tickers"/> optionally narrows to a subset of held tickers.
/// </summary>
public record GetPortfolioEarningsQuery(Guid UserId, string[]? Tickers, int Page, int Limit)
    : IRequest<PortfolioEarningsPageDto>;
