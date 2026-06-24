using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IIncomeStatementRepository : IRepository<IncomeStatement>
{
    Task<List<IncomeStatement>> GetByStockIdsAndPeriodsAsync(
        List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default);

    Task<Dictionary<(Guid StockId, int FiscalYear, string Period), (Guid Id, DateTime CreatedAt, string? Hash)>>
        GetExistingKeysWithHashAsync(List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default);

    Task<List<IncomeStatement>> GetByStockIdAsync(Guid stockId, int fiscalYearFrom, List<string> periods, CancellationToken ct = default);

    /// <summary>
    /// Returns candidate quarterly income statements (Period Q1–Q4) for the given stocks whose period-end
    /// <c>Date</c> falls within [<paramref name="periodEndFrom"/>, <paramref name="periodEndTo"/>]. The
    /// caller matches each earnings row to its report by <c>Revenue</c> (within a small tolerance) inside a
    /// per-row date window, using <c>EpsDiluted</c> and period-end recency only as tiebreakers. Annual (FY)
    /// rows are excluded — an earnings figure is a single quarter.
    /// </summary>
    Task<List<IncomeStatementPeriodMatch>> GetQuarterlyMatchCandidatesAsync(
        List<Guid> stockIds, DateOnly periodEndFrom, DateOnly periodEndTo, CancellationToken ct = default);
}

/// <summary>
/// A quarterly income statement's match fields (<c>Revenue</c>, <c>EpsDiluted</c>, period-end
/// <c>PeriodEnd</c>) plus the resolved fiscal <c>(FiscalYear, Period)</c> — used to match a dashboard
/// earnings event to its 10-Q/10-K report by value within a date window.
/// </summary>
public record IncomeStatementPeriodMatch(
    Guid StockId, decimal Revenue, decimal EpsDiluted, int FiscalYear, string Period, DateOnly PeriodEnd);
