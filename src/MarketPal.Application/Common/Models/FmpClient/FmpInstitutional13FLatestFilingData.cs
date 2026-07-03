namespace MarketPal.Application.Common.Models.FmpClient;

/// <summary>One row of FMP's rolling latest-13F-filings feed (newest first).</summary>
public record FmpInstitutional13FLatestFilingData(
    string Cik,
    string Name,
    DateOnly PeriodDate,       // quarter-end the filing reports on ("date")
    DateTime? FilingDate,
    DateTime? AcceptedDate,
    string FormType            // "13F-HR", "13F-HR/A" (amendment), …
);
