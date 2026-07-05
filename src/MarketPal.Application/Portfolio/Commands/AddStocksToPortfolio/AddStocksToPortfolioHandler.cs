using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Market;
using MarketPal.Domain.Portfolio;
using MediatR;

namespace MarketPal.Application.Portfolio.Commands.AddStocksToPortfolio;

public class AddStocksToPortfolioHandler(
    IStockRepository stockRepository,
    IPortfolioRepository portfolioRepository)
    : IRequestHandler<AddStocksToPortfolioCommand, AddStocksToPortfolioResult>
{
    public async Task<AddStocksToPortfolioResult> Handle(AddStocksToPortfolioCommand request, CancellationToken ct)
    {
        // Normalize tickers: uppercase + dedupe
        var normalizedTickers = request.Tickers
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim().ToUpper())
            .Distinct()
            .ToList();

        if (normalizedTickers.Count == 0)
            return new AddStocksToPortfolioResult(0, []);

        // Resolve tickers -> stock IDs (Stock-typed only — indices like ^SP500TR aren't holdings)
        var tickerToId = await stockRepository.GetTickerIdMapAsync(normalizedTickers, AssetType.Stock, ct);

        var notFoundTickers = normalizedTickers
            .Where(t => !tickerToId.ContainsKey(t))
            .ToList();

        if (tickerToId.Count == 0)
            return new AddStocksToPortfolioResult(0, notFoundTickers);

        // Skip stocks already held
        var candidateStockIds = tickerToId.Values.ToList();
        var existingStockIds = await portfolioRepository.GetExistingStockIdsAsync(
            request.UserId, candidateStockIds, ct);

        var toInsertStockIds = candidateStockIds
            .Where(id => !existingStockIds.Contains(id))
            .ToList();

        if (toInsertStockIds.Count == 0)
            return new AddStocksToPortfolioResult(0, notFoundTickers);

        var now = DateTime.UtcNow;
        var toInsert = toInsertStockIds.Select(stockId => new PortfolioHolding
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            StockId = stockId,
            CreatedAt = now,
            UpdatedAt = now
        }).ToList();

        portfolioRepository.AddHoldings(toInsert);
        await portfolioRepository.SaveChangesAsync(ct);

        return new AddStocksToPortfolioResult(toInsert.Count, notFoundTickers);
    }
}
