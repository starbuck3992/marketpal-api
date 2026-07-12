using MarketPal.Domain.Investors;

namespace MarketPal.Application.Common.Interfaces;

public interface IStockHolderRepository : IRepository<StockHolder>
{
    Task<bool> ExistsForQuarterAsync(string symbol, int year, int quarter, CancellationToken ct = default);

    /// <summary>Paged holders of one (symbol, quarter), largest position value first.</summary>
    Task<(List<StockHolder> Items, int Total)> GetPagedAsync(
        string symbol, int year, int quarter, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Bulk-deletes the quarter's rows before a re-import (amendments restate the data).</summary>
    Task<int> DeleteForQuarterAsync(string symbol, int year, int quarter, CancellationToken ct = default);
}
