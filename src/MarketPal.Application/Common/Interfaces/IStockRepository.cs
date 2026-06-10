using MarketPal.Domain.Market;

namespace MarketPal.Application.Common.Interfaces;

public interface IStockRepository : IRepository<Stock>
{
    Task<Stock?> GetByTickerAsync(string ticker, CancellationToken ct = default);
    Task<List<Stock>> GetByTickersAsync(IEnumerable<string> tickers, CancellationToken ct = default);
    Task<List<Stock>> GetSummaryByTickersAsync(IEnumerable<string> tickers, CancellationToken ct = default);
    Task<Dictionary<string, Guid>> GetTickerIdMapAsync(IEnumerable<string> tickers, CancellationToken ct = default);
    Task<Dictionary<string, Guid>> GetCusipIdMapAsync(IEnumerable<string> cusips, CancellationToken ct = default);
    Task<List<Stock>> SearchAsync(string query, CancellationToken ct = default);
}