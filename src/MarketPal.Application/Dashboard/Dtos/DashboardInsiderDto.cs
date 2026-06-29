namespace MarketPal.Application.Dashboard.Dtos;

/// <summary>
/// One insider trade for a dashboard-source company (portfolio or a watchlist). `Id` is the insider
/// trade row id — pass it to the AI summary endpoints (`/ai/insider/{id}/summary`); use a
/// freshly-fetched id. The AI summary covers the stock's insider activity in the 90 days up to this
/// trade's transaction date, so every trade sharing a `(StockId, TransactionDate)` shares one summary
/// — `AiSummaryAvailable`/`AiSummaryUnlocked` reflect that shared row.
/// </summary>
public record DashboardInsiderDto(
    Guid Id,
    Guid StockId,
    string Ticker,
    string CompanyName,
    DateTime FilingDate,
    DateTime TransactionDate,
    string ReportingName,
    string TypeOfOwner,
    string TransactionType,
    string TransactionCategory,
    string SentimentDirection,
    string AcquisitionOrDisposition,
    string DirectOrIndirect,
    string FormType,
    string FormTypeBase,
    decimal SecuritiesTransacted,
    decimal SecuritiesOwned,
    decimal Price,
    decimal TransactionValue,
    decimal? PercentageOfHoldings,
    string? SecurityName,
    string Url,
    bool AiSummaryAvailable,
    bool AiSummaryUnlocked,
    bool IsRead);
