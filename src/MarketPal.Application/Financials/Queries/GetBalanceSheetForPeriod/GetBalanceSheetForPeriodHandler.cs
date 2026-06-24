using MarketPal.Application.Financials.Queries.GetBalanceSheets;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetBalanceSheetForPeriod;

/// <summary>
/// Reuses the batch query (read + YoY pairing + property filter) and selects the single target
/// (FiscalYear, Period). See <see cref="GetIncomeStatementForPeriod.GetIncomeStatementForPeriodHandler"/>.
/// </summary>
public class GetBalanceSheetForPeriodHandler(ISender sender)
    : IRequestHandler<GetBalanceSheetForPeriodQuery, GetBalanceSheetForPeriodResult>
{
    private static readonly HashSet<string> ValidPeriods = ["Q1", "Q2", "Q3", "Q4", "FY"];

    public async Task<GetBalanceSheetForPeriodResult> Handle(
        GetBalanceSheetForPeriodQuery request, CancellationToken ct)
    {
        var period = request.Period.ToUpper();
        if (!ValidPeriods.Contains(period))
            return new GetBalanceSheetForPeriodResult(true, false, null);

        var batch = await sender.Send(
            new GetBalanceSheetsQuery(request.Ticker, request.FiscalYear, period, request.Properties), ct);

        if (!batch.StockFound)
            return new GetBalanceSheetForPeriodResult(false, true, null);

        var dto = batch.Data.FirstOrDefault(d => d.FiscalYear == request.FiscalYear && d.Period == period);
        return new GetBalanceSheetForPeriodResult(true, true, dto);
    }
}
