namespace MarketPal.Application.Reports.Dtos;

public record WatchlistWeeklyReportDto(
    DateOnly WeekStart,
    DateOnly WeekEnd,
    string Summary,                         // up to 4 sentences synthesising the week
    List<StockReportItemDto> Stocks,        // only stocks Claude wrote about
    List<string> QuietStocks);              // tickers that were filtered out (no notable activity)

public record StockReportItemDto(
    string Ticker,
    decimal PriceChangePct,
    string Headline,                        // 1-line synthesis of the week for this stock
    List<string> Drivers,                   // specific events that caused the move
    string Outlook,                         // "Bullish" | "Bearish" | "Neutral"
    List<string> WatchPoints);              // upcoming things to watch (earnings, etc.)
