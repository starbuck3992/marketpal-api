namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpInsiderTradeData(
    string Symbol,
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
    string Url);
