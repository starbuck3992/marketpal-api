using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetBalanceSheets;

public class GetBalanceSheetsHandler(
    IStockRepository stockRepository,
    IBalanceSheetRepository balanceSheetRepository)
    : IRequestHandler<GetBalanceSheetsQuery, GetBalanceSheetsResult>
{
    private static readonly HashSet<string> ValidPeriods = ["Q1", "Q2", "Q3", "Q4", "FY", "quarter"];

    public async Task<GetBalanceSheetsResult> Handle(GetBalanceSheetsQuery request, CancellationToken ct)
    {
        var periodUpper = request.Period.ToUpper();

        if (!ValidPeriods.Contains(request.Period.ToLower() == "quarter" ? "quarter" : periodUpper))
            return new GetBalanceSheetsResult(true, false, []);

        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetBalanceSheetsResult(false, true, []);

        var periods = request.Period.ToLower() == "quarter"
            ? ["Q1", "Q2", "Q3", "Q4"]
            : new List<string> { periodUpper };

        // Fetch extra records for YoY growth calculation (1 extra FY or 4 extra quarters)
        var extraRecords = periods.Contains("FY") ? 1 : 4;
        var statements = await balanceSheetRepository.GetByStockIdAsync(
            stock.Id, request.Limit + extraRecords, periods, ct);

        var dtos = YoyGrowthCalculator.WithGrowth(
            statements,
            s => new BalanceSheetDto(
            Date: s.Date,
            Period: s.Period,
            FiscalYear: s.FiscalYear,
            ReportedCurrency: s.ReportedCurrency,
            CashAndCashEquivalents: s.CashAndCashEquivalents,
            ShortTermInvestments: s.ShortTermInvestments,
            CashAndShortTermInvestments: s.CashAndShortTermInvestments,
            NetReceivables: s.NetReceivables,
            AccountsReceivables: s.AccountsReceivables,
            OtherReceivables: s.OtherReceivables,
            Inventory: s.Inventory,
            Prepaids: s.Prepaids,
            OtherCurrentAssets: s.OtherCurrentAssets,
            TotalCurrentAssets: s.TotalCurrentAssets,
            PropertyPlantEquipmentNet: s.PropertyPlantEquipmentNet,
            Goodwill: s.Goodwill,
            IntangibleAssets: s.IntangibleAssets,
            GoodwillAndIntangibleAssets: s.GoodwillAndIntangibleAssets,
            LongTermInvestments: s.LongTermInvestments,
            TaxAssets: s.TaxAssets,
            OtherNonCurrentAssets: s.OtherNonCurrentAssets,
            TotalNonCurrentAssets: s.TotalNonCurrentAssets,
            OtherAssets: s.OtherAssets,
            TotalAssets: s.TotalAssets,
            TotalPayables: s.TotalPayables,
            AccountPayables: s.AccountPayables,
            OtherPayables: s.OtherPayables,
            AccruedExpenses: s.AccruedExpenses,
            ShortTermDebt: s.ShortTermDebt,
            CapitalLeaseObligationsCurrent: s.CapitalLeaseObligationsCurrent,
            TaxPayables: s.TaxPayables,
            DeferredRevenue: s.DeferredRevenue,
            OtherCurrentLiabilities: s.OtherCurrentLiabilities,
            TotalCurrentLiabilities: s.TotalCurrentLiabilities,
            LongTermDebt: s.LongTermDebt,
            CapitalLeaseObligationsNonCurrent: s.CapitalLeaseObligationsNonCurrent,
            DeferredRevenueNonCurrent: s.DeferredRevenueNonCurrent,
            DeferredTaxLiabilitiesNonCurrent: s.DeferredTaxLiabilitiesNonCurrent,
            OtherNonCurrentLiabilities: s.OtherNonCurrentLiabilities,
            TotalNonCurrentLiabilities: s.TotalNonCurrentLiabilities,
            OtherLiabilities: s.OtherLiabilities,
            CapitalLeaseObligations: s.CapitalLeaseObligations,
            TotalLiabilities: s.TotalLiabilities,
            TreasuryStock: s.TreasuryStock,
            PreferredStock: s.PreferredStock,
            CommonStock: s.CommonStock,
            RetainedEarnings: s.RetainedEarnings,
            AdditionalPaidInCapital: s.AdditionalPaidInCapital,
            AccumulatedOtherComprehensiveIncomeLoss: s.AccumulatedOtherComprehensiveIncomeLoss,
            OtherTotalStockholdersEquity: s.OtherTotalStockholdersEquity,
            TotalStockholdersEquity: s.TotalStockholdersEquity,
            TotalEquity: s.TotalEquity,
            MinorityInterest: s.MinorityInterest,
            TotalLiabilitiesAndTotalEquity: s.TotalLiabilitiesAndTotalEquity,
            TotalInvestments: s.TotalInvestments,
            TotalDebt: s.TotalDebt,
            NetDebt: s.NetDebt
        ),
            s => s.FiscalYear,
            s => s.Period,
            request.Limit);

        PropertyFilter.Apply(dtos, PropertyFilter.Normalize(request.Properties));

        return new GetBalanceSheetsResult(true, true, dtos);
    }
}
