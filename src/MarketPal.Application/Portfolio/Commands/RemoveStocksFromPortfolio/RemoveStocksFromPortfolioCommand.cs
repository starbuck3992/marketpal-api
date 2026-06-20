using MediatR;

namespace MarketPal.Application.Portfolio.Commands.RemoveStocksFromPortfolio;

public record RemoveStocksFromPortfolioCommand(Guid UserId, List<string> Tickers)
    : IRequest<RemoveStocksFromPortfolioResult>;

public record RemoveStocksFromPortfolioResult(int RemovedCount);
