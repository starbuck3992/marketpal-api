using MarketPal.Domain.Market;

namespace MarketPal.Application.Common.Interfaces;

public interface IStockQuoteRepository : IRepository<StockQuote>
{
    Task<List<StockQuote>> GetByStockIdsAsync(List<Guid> stockIds, CancellationToken ct = default);
}