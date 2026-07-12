using MarketPal.Domain.Market;

namespace MarketPal.Application.Common.Interfaces;

public interface IStockQuoteRepository : IRepository<StockQuote>
{
    Task<List<StockQuote>> GetByStockIdsAsync(List<Guid> stockIds, CancellationToken ct = default);

    /// <summary>Read-only single-field projection — for read paths that only need the ownership denominator.</summary>
    Task<decimal?> GetSharesOutstandingAsync(Guid stockId, CancellationToken ct = default);
}