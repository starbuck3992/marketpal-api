using MarketPal.Application.Financials.Dtos;
using MarketPal.Application.Financials.Queries.GetBalanceSheets;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetBalanceSheetsBatch;

/// <summary>
/// Resolves each requested cell via the range query (read + YoY pairing + property filter) and picks the
/// single (FiscalYear, Period). Data is null for an unknown ticker, invalid period, or missing report.
/// </summary>
public class GetBalanceSheetsBatchHandler(ISender sender)
    : IRequestHandler<GetBalanceSheetsBatchQuery, List<ReportItem<BalanceSheetDto>>>
{
    private static readonly HashSet<string> ValidPeriods = ["Q1", "Q2", "Q3", "Q4", "FY"];

    public async Task<List<ReportItem<BalanceSheetDto>>> Handle(
        GetBalanceSheetsBatchQuery request, CancellationToken ct)
    {
        var results = new List<ReportItem<BalanceSheetDto>>(request.Items.Count);

        foreach (var item in request.Items)
        {
            var period = item.Period.ToUpper();
            BalanceSheetDto? data = null;

            if (ValidPeriods.Contains(period))
            {
                var batch = await sender.Send(
                    new GetBalanceSheetsQuery(item.Ticker, item.FiscalYear, period, request.Properties), ct);
                data = batch.Data.FirstOrDefault(d => d.FiscalYear == item.FiscalYear && d.Period == period);
            }

            results.Add(new ReportItem<BalanceSheetDto>(item.Ticker, item.FiscalYear, period, data));
        }

        return results;
    }
}
