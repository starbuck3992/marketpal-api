using MarketPal.Application.Financials.Dtos;
using MarketPal.Application.Financials.Queries.GetRatios;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetRatiosBatch;

/// <summary>
/// Resolves each requested cell via the range query (FMP import + YoY pairing + property filter) and picks
/// the single (FiscalYear, Period). The range query takes "FY" or "quarter" (→ all quarters), so we ask
/// for the right granularity and pick the exact period. Data is null for unknown ticker / invalid period /
/// missing report.
/// </summary>
public class GetRatiosBatchHandler(ISender sender)
    : IRequestHandler<GetRatiosBatchQuery, List<ReportItem<RatiosDto>>>
{
    private static readonly HashSet<string> ValidPeriods = ["Q1", "Q2", "Q3", "Q4", "FY"];

    public async Task<List<ReportItem<RatiosDto>>> Handle(
        GetRatiosBatchQuery request, CancellationToken ct)
    {
        var results = new List<ReportItem<RatiosDto>>(request.Items.Count);

        foreach (var item in request.Items)
        {
            var period = item.Period.ToUpper();
            RatiosDto? data = null;

            if (ValidPeriods.Contains(period))
            {
                var batchPeriod = period == "FY" ? "FY" : "quarter";
                var res = await sender.Send(
                    new GetRatiosQuery(item.Ticker, batchPeriod, item.FiscalYear, request.Properties), ct);
                data = res.Data.FirstOrDefault(d => d.FiscalYear == item.FiscalYear && d.Period == period);
            }

            results.Add(new ReportItem<RatiosDto>(item.Ticker, item.FiscalYear, period, data));
        }

        return results;
    }
}
