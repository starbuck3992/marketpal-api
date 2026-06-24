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
    /// Resolves earnings → report matches by exact value. Returns, for the given stocks, the quarterly
    /// income statements (Period Q1–Q4) whose <c>Revenue</c> is in <paramref name="revenues"/>. The
    /// caller pairs each earnings row to its report by the exact tuple <c>(StockId, Revenue, EpsDiluted)</c>
    /// to recover the fiscal <c>(FiscalYear, Period)</c>. Annual (FY) rows are excluded — an earnings
    /// figure is a single quarter, and FY revenue would never equal a quarter's anyway.
    /// </summary>
    Task<List<IncomeStatementPeriodMatch>> GetQuarterlyMatchesByValueAsync(
        List<Guid> stockIds, List<decimal> revenues, CancellationToken ct = default);
}

/// <summary>
/// A quarterly income statement's exact match key (<c>StockId</c>, <c>Revenue</c>, <c>EpsDiluted</c>)
/// plus the resolved fiscal period — used to match a dashboard earnings event to its 10-Q/10-K report.
/// </summary>
public record IncomeStatementPeriodMatch(
    Guid StockId, decimal Revenue, decimal EpsDiluted, int FiscalYear, string Period);
