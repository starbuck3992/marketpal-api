namespace MarketPal.Application.Dashboard.Dtos;

/// <summary>
/// One earnings event for a dashboard-source company (portfolio or a watchlist). `Id` is the
/// earnings row id — pass it to the AI summary endpoints (`/ai/earnings/{id}/summary`); use a
/// freshly-fetched id. Surprise % = how far the actual beat (+) / missed (−) the estimate.
///
/// <see cref="FiscalYear"/> / <see cref="Period"/> are the matched 10-Q/10-K report keys, resolved at
/// read time by an exact (Revenue, EpsDiluted) value match against the quarterly income statements.
/// Both are null until the report is filed and imported (announcements precede the filing), or when
/// no exact match exists. When present, the FE can pull the full report (income/balance/cash-flow/
/// ratios/key-metrics) for that quarter via the `/stocks/{ticker}` financial endpoints.
/// </summary>
public record DashboardEarningsDto(
    Guid Id,
    Guid StockId,
    string Ticker,
    string CompanyName,
    DateOnly Date,
    string? AnnouncementTime,
    bool Reported,
    decimal? EpsActual,
    decimal? EpsEstimated,
    decimal? EpsSurprisePct,
    decimal? RevenueActual,
    decimal? RevenueEstimated,
    decimal? RevenueSurprisePct,
    int? FiscalYear,
    string? Period,
    bool AiSummaryAvailable,
    bool AiSummaryUnlocked);
