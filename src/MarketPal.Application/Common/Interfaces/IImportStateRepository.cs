using MarketPal.Domain.Market;

namespace MarketPal.Application.Common.Interfaces;

public interface IImportStateRepository : IRepository<StockImportState>
{
    /// <summary>Last import timestamp for (stock, dataType), or null if it has never been imported.</summary>
    Task<DateTime?> GetLastImportedAtAsync(Guid stockId, string dataType, CancellationToken ct = default);

    /// <summary>
    /// Upserts the (stock, dataType) freshness marker to <paramref name="importedAt"/>.
    /// Best-effort: a concurrent first-import race is swallowed — the marker ends up set either way.
    /// </summary>
    Task MarkImportedAsync(Guid stockId, string dataType, DateTime importedAt, CancellationToken ct = default);
}
