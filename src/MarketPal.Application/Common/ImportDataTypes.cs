namespace MarketPal.Application.Common;

/// <summary>
/// Canonical DataType values for <see cref="MarketPal.Domain.Market.StockImportState"/> — the
/// per-stock on-demand-import freshness markers. Use these constants instead of string literals
/// so the values stay consistent across handlers.
/// </summary>
public static class ImportDataTypes
{
    public const string InsiderTrades = "InsiderTrades";

    // Gates the multi-quarter backfill of investors.stock_positions_summaries for the
    // all-institutions ownership-history trend (throttled per stock, quarterly data).
    public const string StockPositionsHistory = "StockPositionsHistory";
}
