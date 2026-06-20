using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Portfolio.Commands.RemoveStocksFromPortfolio;

public class RemoveStocksFromPortfolioHandler(
    IStockRepository stockRepository,
    IPortfolioRepository portfolioRepository)
    : IRequestHandler<RemoveStocksFromPortfolioCommand, RemoveStocksFromPortfolioResult>
{
    public async Task<RemoveStocksFromPortfolioResult> Handle(RemoveStocksFromPortfolioCommand request, CancellationToken ct)
    {
        var normalizedTickers = request.Tickers
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim().ToUpper())
            .Distinct()
            .ToList();

        if (normalizedTickers.Count == 0)
            return new RemoveStocksFromPortfolioResult(0);

        var tickerToId = await stockRepository.GetTickerIdMapAsync(normalizedTickers, ct);
        if (tickerToId.Count == 0)
            return new RemoveStocksFromPortfolioResult(0);

        var removed = await portfolioRepository.RemoveHoldingsAsync(
            request.UserId, tickerToId.Values.ToList(), ct);

        return new RemoveStocksFromPortfolioResult(removed);
    }
}
