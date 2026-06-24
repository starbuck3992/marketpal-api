using MarketPal.Application.Financials.Dtos;
using MarketPal.Application.Financials.Queries.GetCashFlowStatements;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetCashFlowStatementsBatch;

/// <summary>
/// Resolves each requested cell via the range query (read + YoY pairing + property filter) and picks the
/// single (FiscalYear, Period). Data is null for an unknown ticker, invalid period, or missing report.
/// </summary>
public class GetCashFlowStatementsBatchHandler(ISender sender)
    : IRequestHandler<GetCashFlowStatementsBatchQuery, List<ReportItem<CashFlowStatementDto>>>
{
    private static readonly HashSet<string> ValidPeriods = ["Q1", "Q2", "Q3", "Q4", "FY"];

    public async Task<List<ReportItem<CashFlowStatementDto>>> Handle(
        GetCashFlowStatementsBatchQuery request, CancellationToken ct)
    {
        var results = new List<ReportItem<CashFlowStatementDto>>(request.Items.Count);

        foreach (var item in request.Items)
        {
            var period = item.Period.ToUpper();
            CashFlowStatementDto? data = null;

            if (ValidPeriods.Contains(period))
            {
                var batch = await sender.Send(
                    new GetCashFlowStatementsQuery(item.Ticker, item.FiscalYear, period, request.Properties), ct);
                data = batch.Data.FirstOrDefault(d => d.FiscalYear == item.FiscalYear && d.Period == period);
            }

            results.Add(new ReportItem<CashFlowStatementDto>(item.Ticker, item.FiscalYear, period, data));
        }

        return results;
    }
}
