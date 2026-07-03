using MarketPal.Domain.Investors;

namespace MarketPal.Application.Common.Interfaces;

public interface IStockPositionsSummaryRepository : IRepository<StockPositionsSummary>
{
    Task<StockPositionsSummary?> GetAsync(string symbol, int year, int quarter, CancellationToken ct = default);
}
