using MarketPal.Application.Common.Models;
using MarketPal.Domain.Market;

namespace MarketPal.Application.Common.Interfaces;

public interface IStockRepository : IRepository<Stock>
{
    Task<Stock?> GetByTickerAsync(string ticker, CancellationToken ct = default);
    Task<List<Stock>> GetByTickersAsync(IEnumerable<string> tickers, CancellationToken ct = default);
    Task<List<Stock>> GetSummaryByTickersAsync(IEnumerable<string> tickers, CancellationToken ct = default);
    Task<Dictionary<string, Guid>> GetTickerIdMapAsync(IEnumerable<string> tickers, CancellationToken ct = default);

    /// <summary>Ticker → Id map restricted to a single AssetType (e.g. Stock) — excludes indices such as ^SP500TR.</summary>
    Task<Dictionary<string, Guid>> GetTickerIdMapAsync(IEnumerable<string> tickers, AssetType assetType, CancellationToken ct = default);

    /// <summary>Cusip → StockId. CUSIP is immutable across ticker renames, so it links holdings that ticker matching misses (e.g. ZI→GTM).</summary>
    Task<Dictionary<string, Guid>> GetCusipIdMapAsync(IEnumerable<string> cusips, CancellationToken ct = default);

    Task<List<Stock>> SearchAsync(string query, CancellationToken ct = default);
    Task<Dictionary<Guid, StockSummary>> GetSummariesByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
}