namespace MarketPal.Application.Financials.Dtos;

public record InsiderTradeDto(
    DateTime FilingDate,
    DateTime TransactionDate,
    string ReportingCik,
    string? CompanyCik,
    string TransactionType,
    long SecuritiesOwned,
    string ReportingName,
    string TypeOfOwner,
    string AcquisitionOrDisposition,
    string DirectOrIndirect,
    string FormType,
    long SecuritiesTransacted,
    decimal Price,
    string? SecurityName,
    string Url);
