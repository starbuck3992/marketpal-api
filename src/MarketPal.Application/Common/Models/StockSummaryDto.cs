namespace MarketPal.Application.Common.Models;

/// <summary>
/// Lightweight stock view for list contexts (watchlist rows, comparisons).
/// Skips heavy Profile fields (description, ceo, website, employees) and the
/// Czech translation pipeline. Use <see cref="StockDetailDto"/> for the full
/// single-stock view.
/// </summary>
public record StockSummaryDto(
    Guid Id,
    string Ticker,
    string Name,
    string Exchange,
    string Sector,
    string Currency,
    string? LogoUrl,
    decimal? Price,
    decimal? Change,
    decimal? ChangePct,
    decimal? MarketCap);
