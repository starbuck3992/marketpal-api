using MarketPal.Application.Financials.Dtos;
using MarketPal.Application.Financials.Queries.GetIncomeStatements;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetIncomeStatementsBatch;

/// <summary>
/// Resolves each requested cell via the range query (read + YoY pairing + property filter) and picks the
/// single (FiscalYear, Period). Data is null for an unknown ticker, invalid period, or missing report.
/// </summary>
public class GetIncomeStatementsBatchHandler(ISender sender)
    : IRequestHandler<GetIncomeStatementsBatchQuery, List<ReportItem<IncomeStatementDto>>>
{
    private static readonly HashSet<string> ValidPeriods = ["Q1", "Q2", "Q3", "Q4", "FY"];

    public async Task<List<ReportItem<IncomeStatementDto>>> Handle(
        GetIncomeStatementsBatchQuery request, CancellationToken ct)
    {
        var results = new List<ReportItem<IncomeStatementDto>>(request.Items.Count);

        foreach (var item in request.Items)
        {
            var period = item.Period.ToUpper();
            IncomeStatementDto? data = null;

            if (ValidPeriods.Contains(period))
            {
                var batch = await sender.Send(
                    new GetIncomeStatementsQuery(item.Ticker, item.FiscalYear, period, request.Properties), ct);
                data = batch.Data.FirstOrDefault(d => d.FiscalYear == item.FiscalYear && d.Period == period);
            }

            results.Add(new ReportItem<IncomeStatementDto>(item.Ticker, item.FiscalYear, period, data));
        }

        return results;
    }
}
