namespace MarketPal.Application.Financials.Dtos;

public record InsiderTradeDto(
    DateTime FilingDate,
    DateTime TransactionDate,
    string ReportingCik,
    string? CompanyCik,
    string TransactionType,
    decimal SecuritiesOwned,
    string ReportingName,
    string TypeOfOwner,
    string AcquisitionOrDisposition,
    string DirectOrIndirect,
    string FormType,
    decimal SecuritiesTransacted,
    decimal Price,
    string? SecurityName,
    string Url,

    // Computed fields — derived from raw data for FE filtering and chart rendering
    decimal TransactionValue,
    decimal? PercentageOfHoldings,
    string TransactionCategory,
    string SentimentDirection,
    string FormTypeBase);
