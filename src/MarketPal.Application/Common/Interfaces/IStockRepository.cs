using MarketPal.Application.Common.Models;
using MarketPal.Domain.Market;

namespace MarketPal.Application.Common.Interfaces;

public interface IStockRepository : IRepository<Stock>
{
    Task<Stock?> GetByTickerAsync(string ticker, CancellationToken ct = default);
    Task<List<Stock>> GetByTickersAsync(IEnumerable<string> tickers, CancellationToken ct = default);
    Task<List<Stock>> GetSummaryByTickersAsync(IEnumerable<string> tickers, CancellationToken ct = default);
    Task<Dictionary<string, Guid>> GetTickerIdMapAsync(IEnumerable<string> tickers, CancellationToken ct = default);
    Task<List<Stock>> SearchAsync(string query, CancellationToken ct = default);
    Task<Dictionary<Guid, StockSummary>> GetSummariesByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
}