using MarketPal.Application.Financials.Queries.GetKeyMetrics;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetKeyMetricsForPeriod;

/// <summary>
/// Reuses the batch query (FMP import + YoY pairing + property filter) and selects the single target
/// (FiscalYear, Period). The batch takes "FY" or "quarter" (→ all quarters), so we request the right
/// granularity and then pick the exact period.
/// </summary>
public class GetKeyMetricsForPeriodHandler(ISender sender)
    : IRequestHandler<GetKeyMetricsForPeriodQuery, GetKeyMetricsForPeriodResult>
{
    private static readonly HashSet<string> ValidPeriods = ["Q1", "Q2", "Q3", "Q4", "FY"];

    public async Task<GetKeyMetricsForPeriodResult> Handle(
        GetKeyMetricsForPeriodQuery request, CancellationToken ct)
    {
        var period = request.Period.ToUpper();
        if (!ValidPeriods.Contains(period))
            return new GetKeyMetricsForPeriodResult(true, false, null);

        var batchPeriod = period == "FY" ? "FY" : "quarter";
        var batch = await sender.Send(
            new GetKeyMetricsQuery(request.Ticker, batchPeriod, request.FiscalYear, request.Properties), ct);

        if (!batch.StockFound)
            return new GetKeyMetricsForPeriodResult(false, true, null);

        var dto = batch.Data.FirstOrDefault(d => d.FiscalYear == request.FiscalYear && d.Period == period);
        return new GetKeyMetricsForPeriodResult(true, true, dto);
    }
}
