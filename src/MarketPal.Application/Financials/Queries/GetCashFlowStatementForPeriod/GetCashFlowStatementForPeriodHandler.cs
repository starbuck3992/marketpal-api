using MarketPal.Application.Financials.Queries.GetCashFlowStatements;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetCashFlowStatementForPeriod;

/// <summary>
/// Reuses the batch query (read + YoY pairing + property filter) and selects the single target
/// (FiscalYear, Period). See <see cref="GetIncomeStatementForPeriod.GetIncomeStatementForPeriodHandler"/>.
/// </summary>
public class GetCashFlowStatementForPeriodHandler(ISender sender)
    : IRequestHandler<GetCashFlowStatementForPeriodQuery, GetCashFlowStatementForPeriodResult>
{
    private static readonly HashSet<string> ValidPeriods = ["Q1", "Q2", "Q3", "Q4", "FY"];

    public async Task<GetCashFlowStatementForPeriodResult> Handle(
        GetCashFlowStatementForPeriodQuery request, CancellationToken ct)
    {
        var period = request.Period.ToUpper();
        if (!ValidPeriods.Contains(period))
            return new GetCashFlowStatementForPeriodResult(true, false, null);

        var batch = await sender.Send(
            new GetCashFlowStatementsQuery(request.Ticker, request.FiscalYear, period, request.Properties), ct);

        if (!batch.StockFound)
            return new GetCashFlowStatementForPeriodResult(false, true, null);

        var dto = batch.Data.FirstOrDefault(d => d.FiscalYear == request.FiscalYear && d.Period == period);
        return new GetCashFlowStatementForPeriodResult(true, true, dto);
    }
}
