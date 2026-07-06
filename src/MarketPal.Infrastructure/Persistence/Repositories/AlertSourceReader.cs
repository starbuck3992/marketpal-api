using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Common;
using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class AlertSourceReader(AppDbContext context) : IAlertSourceReader
{
    public async Task<Dictionary<Guid, DateTime>> GetMetricMaxChangeAsync(
        IReadOnlyCollection<Guid> stockIds, CancellationToken ct = default)
    {
        var result = new Dictionary<Guid, DateTime>();
        if (stockIds.Count == 0) return result;

        await MergeMaxAsync<IncomeStatement>(result, stockIds, ct);
        await MergeMaxAsync<BalanceSheet>(result, stockIds, ct);
        await MergeMaxAsync<CashFlowStatement>(result, stockIds, ct);
        await MergeMaxAsync<KeyMetrics>(result, stockIds, ct);
        await MergeMaxAsync<Ratios>(result, stockIds, ct);
        return result;
    }

    private async Task MergeMaxAsync<T>(
        Dictionary<Guid, DateTime> acc, IReadOnlyCollection<Guid> stockIds, CancellationToken ct)
        where T : BaseEntity, IPeriodStatement
    {
        var rows = await context.Set<T>()
            .AsNoTracking()
            .Where(e => stockIds.Contains(e.StockId))
            .GroupBy(e => e.StockId)
            .Select(g => new { StockId = g.Key, Max = g.Max(e => e.UpdatedAt) })
            .ToListAsync(ct);

        foreach (var r in rows)
            if (!acc.TryGetValue(r.StockId, out var cur) || r.Max > cur)
                acc[r.StockId] = r.Max;
    }

    public async Task<LatestMetricValue?> ReadLatestMetricAsync(
        string source, Guid stockId, bool annual, string metricName, CancellationToken ct = default) =>
        source switch
        {
            "IncomeStatement" => await ReadLatestAsync<IncomeStatement>(stockId, annual, metricName, ct),
            "BalanceSheet" => await ReadLatestAsync<BalanceSheet>(stockId, annual, metricName, ct),
            "CashFlowStatement" => await ReadLatestAsync<CashFlowStatement>(stockId, annual, metricName, ct),
            "KeyMetrics" => await ReadLatestAsync<KeyMetrics>(stockId, annual, metricName, ct),
            "Ratios" => await ReadLatestAsync<Ratios>(stockId, annual, metricName, ct),
            _ => null
        };

    private async Task<LatestMetricValue?> ReadLatestAsync<T>(
        Guid stockId, bool annual, string metricName, CancellationToken ct)
        where T : BaseEntity, IPeriodStatement
    {
        var query = context.Set<T>().AsNoTracking().Where(e => e.StockId == stockId);
        query = annual ? query.Where(e => e.Period == "FY") : query.Where(e => e.Period != "FY");

        var row = await query
            .OrderByDescending(e => e.FiscalYear)
            .ThenByDescending(e => e.Period)
            .Select(e => new { e.FiscalYear, e.Period, Value = EF.Property<decimal?>(e, metricName) })
            .FirstOrDefaultAsync(ct);

        return row is null ? null : new LatestMetricValue(row.Value, row.FiscalYear, row.Period);
    }

    public async Task<List<EarningsActualEvent>> GetEarningsActualsSinceAsync(
        Guid stockId, DateTime since, CancellationToken ct = default) =>
        await context.EarningsCalendars
            .AsNoTracking()
            .Where(e => e.StockId == stockId && e.ActualsLandedAt != null && e.ActualsLandedAt > since)
            .OrderBy(e => e.ActualsLandedAt)
            .Select(e => new EarningsActualEvent(e.Date, e.ActualsLandedAt!.Value))
            .ToListAsync(ct);

    public async Task<List<InsiderTradeEvent>> GetInsiderTradesSinceAsync(
        Guid stockId, DateTime since, CancellationToken ct = default) =>
        await context.InsiderTrades
            .AsNoTracking()
            .Where(e => e.StockId == stockId && e.CreatedAt > since)
            .OrderBy(e => e.CreatedAt)
            .Select(e => new InsiderTradeEvent(e.Id, e.CreatedAt))
            .ToListAsync(ct);
}
