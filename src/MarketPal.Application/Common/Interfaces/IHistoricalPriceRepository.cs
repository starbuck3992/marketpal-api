using MarketPal.Domain.Market;

namespace MarketPal.Application.Common.Interfaces;

public interface IHistoricalPriceRepository : IRepository<HistoricalPrice>
{
    /// <summary>
    /// Latest stored date for an instrument at a window granularity, or null if none —
    /// the ingest high-water mark used to compute the next fetch range.
    /// </summary>
    Task<DateOnly?> GetLatestDateAsync(Guid stockId, PriceWindow window, CancellationToken ct = default);

    /// <summary>
    /// Idempotently inserts price rows, skipping any already present on the
    /// (StockId, Window, Date) unique index. Returns the number of rows newly inserted.
    /// </summary>
    Task<int> UpsertAsync(IReadOnlyList<HistoricalPrice> prices, CancellationToken ct = default);
}
