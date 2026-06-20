using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Portfolio.Dtos;
using MediatR;

namespace MarketPal.Application.Portfolio.Queries.GetPortfolio;

public class GetPortfolioHandler(IPortfolioRepository portfolioRepository)
    : IRequestHandler<GetPortfolioQuery, List<PortfolioHoldingDto>>
{
    public async Task<List<PortfolioHoldingDto>> Handle(GetPortfolioQuery request, CancellationToken ct)
    {
        var holdings = await portfolioRepository.GetHoldingsAsync(request.UserId, ct);

        return holdings
            .Select(h => new PortfolioHoldingDto(h.Stock.Ticker, h.Stock.Name, h.Stock.LogoUrl))
            .ToList();
    }
}
