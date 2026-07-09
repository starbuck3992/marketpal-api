using MarketPal.Domain.Investors;

namespace MarketPal.Application.Common.Interfaces;

public interface IStockPositionsSummaryRepository : IRepository<StockPositionsSummary>
{
    Task<StockPositionsSummary?> GetAsync(string symbol, int year, int quarter, CancellationToken ct = default);

    /// <summary>All quarters of the all-institutions summary for a symbol, chronological (oldest first).</summary>
    Task<List<StockPositionsSummary>> GetAllForSymbolAsync(string symbol, CancellationToken ct = default);
}
