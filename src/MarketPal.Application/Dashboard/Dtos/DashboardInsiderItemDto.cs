namespace MarketPal.Application.Dashboard.Dtos;

/// <summary>
/// Slim insider item for the dashboard "what's worth attention" strip — the most significant
/// open-market trades (purchases/sales, by dollar value; routine compensation is excluded). Just
/// enough to render a row and link to the full insider/summary view. <see cref="TransactionValue"/>
/// is always non-zero here because only open-market lines (which carry a real price) are included.
/// </summary>
public record DashboardInsiderItemDto(
    Guid Id,
    Guid StockId,
    string Ticker,
    DateTime TransactionDate,
    string ReportingName,
    string TransactionCategory,
    string SentimentDirection,
    decimal TransactionValue,
    bool AiSummaryAvailable,
    bool IsRead);
