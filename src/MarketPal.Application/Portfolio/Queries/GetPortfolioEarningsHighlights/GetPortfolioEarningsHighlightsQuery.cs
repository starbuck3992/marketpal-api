using MarketPal.Application.Portfolio.Dtos;
using MediatR;

namespace MarketPal.Application.Portfolio.Queries.GetPortfolioEarningsHighlights;

public record GetPortfolioEarningsHighlightsQuery(Guid UserId, int Limit = 5)
    : IRequest<List<DashboardEarningsItemDto>>;
