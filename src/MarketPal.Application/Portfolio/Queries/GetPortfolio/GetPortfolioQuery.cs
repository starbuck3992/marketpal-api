using MarketPal.Application.Portfolio.Dtos;
using MediatR;

namespace MarketPal.Application.Portfolio.Queries.GetPortfolio;

public record GetPortfolioQuery(Guid UserId) : IRequest<List<PortfolioHoldingDto>>;
