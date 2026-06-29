using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IInsiderTradeRepository : IRepository<InsiderTrade>
{
    Task<HashSet<string>> GetExistingUrlsAsync(IEnumerable<string> urls, CancellationToken ct = default);
    Task<HashSet<(string Url, decimal SecuritiesTransacted, DateTime TransactionDate, string? SecurityName)>>
        GetExistingCompositeKeysAsync(Guid stockId, IEnumerable<string> urls, CancellationToken ct = default);
    Task<int> CountByStockIdAsync(Guid stockId, CancellationToken ct = default);
    Task<List<InsiderTrade>> GetByStockIdAsync(Guid stockId, DateTime from, DateTime to, CancellationToken ct = default);

    /// <summary>A single insider trade by its row id, with Stock included (AI summary anchor lookup).</summary>
    Task<InsiderTrade?> GetByIdWithStockAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Paged insider trades for the given stocks (all history), newest filing first, Stock included.
    /// Returns the page slice plus total matching count. Ordered FilingDate desc then Id so paging is
    /// deterministic across rows sharing a filing date.
    /// </summary>
    Task<(List<InsiderTrade> Items, int TotalCount)> GetByStockIdsPagedAsync(
        IEnumerable<Guid> stockIds, int skip, int take, CancellationToken ct = default);

    /// <summary>
    /// The most significant <b>open-market</b> insider trades — purchases (P) and sales (S) only, the
    /// conviction signals — by dollar value (SecuritiesTransacted × Price) for the given stocks filed
    /// on/after <paramref name="filedSince"/>, biggest first, Stock included. Routine compensation
    /// (RSU vesting, option exercises, awards, gifts) is excluded: those carry a $0 transaction price
    /// and aren't a conviction signal, so they'd otherwise pollute a value-ranked strip with $0 rows.
    /// </summary>
    Task<List<InsiderTrade>> GetTopOpenMarketByValueByStockIdsAsync(
        IEnumerable<Guid> stockIds, DateTime filedSince, int limit, CancellationToken ct = default);
}
