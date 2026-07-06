namespace MarketPal.Application.Common.Interfaces;

/// <summary>Latest reported value of a metric for a stock, with the period it came from.</summary>
public record LatestMetricValue(decimal? Value, int FiscalYear, string Period);

/// <summary>An earnings row whose actuals landed (transitioned null → non-null) at a point in time.</summary>
public record EarningsActualEvent(DateOnly Date, DateTime ActualsLandedAt);

/// <summary>A newly-imported insider trade.</summary>
public record InsiderTradeEvent(Guid TradeId, DateTime CreatedAt);

/// <summary>
/// Cross-table read helper for the alert evaluator. Isolates all the source-side EF reads
/// (metric change-detection + latest value, earnings-actuals events, insider events) behind one
/// interface so the Application evaluator stays free of EF Core.
/// </summary>
public interface IAlertSourceReader
{
    /// <summary>
    /// Max <c>UpdatedAt</c> across the five period financial tables, per stock. Only stocks that have
    /// at least one row in some source appear in the result. Drives metric-alert change detection.
    /// </summary>
    Task<Dictionary<Guid, DateTime>> GetMetricMaxChangeAsync(
        IReadOnlyCollection<Guid> stockIds, CancellationToken ct = default);

    /// <summary>Latest reported value of <paramref name="metricName"/> for the stock in the given source
    /// (Annual → latest FY row; else → latest quarter row). Null if the stock has no such row.</summary>
    Task<LatestMetricValue?> ReadLatestMetricAsync(
        string source, Guid stockId, bool annual, string metricName, CancellationToken ct = default);

    /// <summary>Earnings rows for the stock whose actuals landed strictly after <paramref name="since"/>.</summary>
    Task<List<EarningsActualEvent>> GetEarningsActualsSinceAsync(
        Guid stockId, DateTime since, CancellationToken ct = default);

    /// <summary>Insider trades for the stock created strictly after <paramref name="since"/>.</summary>
    Task<List<InsiderTradeEvent>> GetInsiderTradesSinceAsync(
        Guid stockId, DateTime since, CancellationToken ct = default);
}
