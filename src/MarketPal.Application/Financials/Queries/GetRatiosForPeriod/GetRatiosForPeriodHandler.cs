using MarketPal.Application.Financials.Queries.GetRatios;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetRatiosForPeriod;

/// <summary>
/// Reuses the batch query (FMP import + YoY pairing + property filter) and selects the single target
/// (FiscalYear, Period). The batch takes "FY" or "quarter" (→ all quarters), so we request the right
/// granularity and then pick the exact period.
/// </summary>
public class GetRatiosForPeriodHandler(ISender sender)
    : IRequestHandler<GetRatiosForPeriodQuery, GetRatiosForPeriodResult>
{
    private static readonly HashSet<string> ValidPeriods = ["Q1", "Q2", "Q3", "Q4", "FY"];

    public async Task<GetRatiosForPeriodResult> Handle(
        GetRatiosForPeriodQuery request, CancellationToken ct)
    {
        var period = request.Period.ToUpper();
        if (!ValidPeriods.Contains(period))
            return new GetRatiosForPeriodResult(true, false, null);

        var batchPeriod = period == "FY" ? "FY" : "quarter";
        var batch = await sender.Send(
            new GetRatiosQuery(request.Ticker, batchPeriod, request.FiscalYear, request.Properties), ct);

        if (!batch.StockFound)
            return new GetRatiosForPeriodResult(false, true, null);

        var dto = batch.Data.FirstOrDefault(d => d.FiscalYear == request.FiscalYear && d.Period == period);
        return new GetRatiosForPeriodResult(true, true, dto);
    }
}
