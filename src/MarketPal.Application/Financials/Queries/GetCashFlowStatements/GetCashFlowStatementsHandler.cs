using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetCashFlowStatements;

public class GetCashFlowStatementsHandler(
    IStockRepository stockRepository,
    ICashFlowStatementRepository cashFlowStatementRepository)
    : IRequestHandler<GetCashFlowStatementsQuery, GetCashFlowStatementsResult>
{
    private static readonly HashSet<string> ValidPeriods = ["Q1", "Q2", "Q3", "Q4", "FY", "quarter"];

    public async Task<GetCashFlowStatementsResult> Handle(GetCashFlowStatementsQuery request, CancellationToken ct)
    {
        var periodUpper = request.Period.ToUpper();

        if (!ValidPeriods.Contains(request.Period.ToLower() == "quarter" ? "quarter" : periodUpper))
            return new GetCashFlowStatementsResult(true, false, []);

        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetCashFlowStatementsResult(false, true, []);

        var periods = request.Period.ToLower() == "quarter"
            ? ["Q1", "Q2", "Q3", "Q4"]
            : new List<string> { periodUpper };

        // Fetch extra records for YoY growth calculation (1 extra FY or 4 extra quarters)
        var extraRecords = periods.Contains("FY") ? 1 : 4;
        var statements = await cashFlowStatementRepository.GetByStockIdAsync(
            stock.Id, request.Limit + extraRecords, periods, ct);

        var dtos = YoyGrowthCalculator.WithGrowth(
            statements,
            s => new CashFlowStatementDto(
            Date: s.Date,
            Period: s.Period,
            FiscalYear: s.FiscalYear,
            ReportedCurrency: s.ReportedCurrency,
            NetIncome: s.NetIncome,
            DepreciationAndAmortization: s.DepreciationAndAmortization,
            DeferredIncomeTax: s.DeferredIncomeTax,
            StockBasedCompensation: s.StockBasedCompensation,
            ChangeInWorkingCapital: s.ChangeInWorkingCapital,
            AccountsReceivables: s.AccountsReceivables,
            Inventory: s.Inventory,
            AccountsPayables: s.AccountsPayables,
            OtherWorkingCapital: s.OtherWorkingCapital,
            OtherNonCashItems: s.OtherNonCashItems,
            NetCashProvidedByOperatingActivities: s.NetCashProvidedByOperatingActivities,
            InvestmentsInPropertyPlantAndEquipment: s.InvestmentsInPropertyPlantAndEquipment,
            AcquisitionsNet: s.AcquisitionsNet,
            PurchasesOfInvestments: s.PurchasesOfInvestments,
            SalesMaturitiesOfInvestments: s.SalesMaturitiesOfInvestments,
            OtherInvestingActivities: s.OtherInvestingActivities,
            NetCashProvidedByInvestingActivities: s.NetCashProvidedByInvestingActivities,
            NetDebtIssuance: s.NetDebtIssuance,
            LongTermNetDebtIssuance: s.LongTermNetDebtIssuance,
            ShortTermNetDebtIssuance: s.ShortTermNetDebtIssuance,
            NetStockIssuance: s.NetStockIssuance,
            NetCommonStockIssuance: s.NetCommonStockIssuance,
            CommonStockIssuance: s.CommonStockIssuance,
            CommonStockRepurchased: s.CommonStockRepurchased,
            NetPreferredStockIssuance: s.NetPreferredStockIssuance,
            NetDividendsPaid: s.NetDividendsPaid,
            CommonDividendsPaid: s.CommonDividendsPaid,
            PreferredDividendsPaid: s.PreferredDividendsPaid,
            OtherFinancingActivities: s.OtherFinancingActivities,
            NetCashProvidedByFinancingActivities: s.NetCashProvidedByFinancingActivities,
            EffectOfForexChangesOnCash: s.EffectOfForexChangesOnCash,
            NetChangeInCash: s.NetChangeInCash,
            CashAtEndOfPeriod: s.CashAtEndOfPeriod,
            CashAtBeginningOfPeriod: s.CashAtBeginningOfPeriod,
            OperatingCashFlow: s.OperatingCashFlow,
            CapitalExpenditure: s.CapitalExpenditure,
            FreeCashFlow: s.FreeCashFlow,
            IncomeTaxesPaid: s.IncomeTaxesPaid,
            InterestPaid: s.InterestPaid
        ),
            s => s.FiscalYear,
            s => s.Period,
            request.Limit);

        PropertyFilter.Apply(dtos, PropertyFilter.Normalize(request.Properties));

        return new GetCashFlowStatementsResult(true, true, dtos);
    }
}
