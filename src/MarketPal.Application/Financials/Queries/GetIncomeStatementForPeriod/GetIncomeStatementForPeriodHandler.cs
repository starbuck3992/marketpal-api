using MarketPal.Application.Financials.Queries.GetIncomeStatements;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetIncomeStatementForPeriod;

/// <summary>
/// Reuses the batch query (read + YoY pairing + property filter) and selects the single target
/// (FiscalYear, Period). Asking the batch with fiscalYearFrom = the target year means it fetches the
/// prior year internally so the target row still gets its YoY growth.
/// </summary>
public class GetIncomeStatementForPeriodHandler(ISender sender)
    : IRequestHandler<GetIncomeStatementForPeriodQuery, GetIncomeStatementForPeriodResult>
{
    private static readonly HashSet<string> ValidPeriods = ["Q1", "Q2", "Q3", "Q4", "FY"];

    public async Task<GetIncomeStatementForPeriodResult> Handle(
        GetIncomeStatementForPeriodQuery request, CancellationToken ct)
    {
        var period = request.Period.ToUpper();
        if (!ValidPeriods.Contains(period))
            return new GetIncomeStatementForPeriodResult(true, false, null);

        var batch = await sender.Send(
            new GetIncomeStatementsQuery(request.Ticker, request.FiscalYear, period, request.Properties), ct);

        if (!batch.StockFound)
            return new GetIncomeStatementForPeriodResult(false, true, null);

        var dto = batch.Data.FirstOrDefault(d => d.FiscalYear == request.FiscalYear && d.Period == period);
        return new GetIncomeStatementForPeriodResult(true, true, dto);
    }
}
