using MediatR;

namespace MarketPal.Application.Portfolio.Commands.AddStocksToPortfolio;

public record AddStocksToPortfolioCommand(Guid UserId, List<string> Tickers)
    : IRequest<AddStocksToPortfolioResult>;

public record AddStocksToPortfolioResult(int AddedCount, List<string> NotFoundTickers);
