using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetRatiosTtm;

public class GetRatiosTtmHandler(
    IStockRepository stockRepository,
    IRatiosTtmRepository ratiosTtmRepository)
    : IRequestHandler<GetRatiosTtmQuery, GetRatiosTtmResult>
{
    public async Task<GetRatiosTtmResult> Handle(GetRatiosTtmQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetRatiosTtmResult(false, null);

        var ratios = await ratiosTtmRepository.GetByStockIdAsync(stock.Id, ct);
        if (ratios is null)
            return new GetRatiosTtmResult(true, null);

        var dto = new RatiosTtmDto(
            GrossProfitMargin: ratios.GrossProfitMargin,
            EbitMargin: ratios.EbitMargin,
            EbitdaMargin: ratios.EbitdaMargin,
            OperatingProfitMargin: ratios.OperatingProfitMargin,
            PretaxProfitMargin: ratios.PretaxProfitMargin,
            ContinuousOperationsProfitMargin: ratios.ContinuousOperationsProfitMargin,
            NetProfitMargin: ratios.NetProfitMargin,
            BottomLineProfitMargin: ratios.BottomLineProfitMargin,

            ReceivablesTurnover: ratios.ReceivablesTurnover,
            PayablesTurnover: ratios.PayablesTurnover,
            InventoryTurnover: ratios.InventoryTurnover,
            FixedAssetTurnover: ratios.FixedAssetTurnover,
            AssetTurnover: ratios.AssetTurnover,

            CurrentRatio: ratios.CurrentRatio,
            QuickRatio: ratios.QuickRatio,
            SolvencyRatio: ratios.SolvencyRatio,
            CashRatio: ratios.CashRatio,

            PriceToEarningsRatio: ratios.PriceToEarningsRatio,
            PriceToEarningsGrowthRatio: ratios.PriceToEarningsGrowthRatio,
            ForwardPriceToEarningsGrowthRatio: ratios.ForwardPriceToEarningsGrowthRatio,
            PriceToBookRatio: ratios.PriceToBookRatio,
            PriceToSalesRatio: ratios.PriceToSalesRatio,
            PriceToFreeCashFlowRatio: ratios.PriceToFreeCashFlowRatio,
            PriceToOperatingCashFlowRatio: ratios.PriceToOperatingCashFlowRatio,

            DebtToAssetsRatio: ratios.DebtToAssetsRatio,
            DebtToEquityRatio: ratios.DebtToEquityRatio,
            DebtToCapitalRatio: ratios.DebtToCapitalRatio,
            LongTermDebtToCapitalRatio: ratios.LongTermDebtToCapitalRatio,
            FinancialLeverageRatio: ratios.FinancialLeverageRatio,

            WorkingCapitalTurnoverRatio: ratios.WorkingCapitalTurnoverRatio,
            OperatingCashFlowRatio: ratios.OperatingCashFlowRatio,
            OperatingCashFlowSalesRatio: ratios.OperatingCashFlowSalesRatio,
            FreeCashFlowOperatingCashFlowRatio: ratios.FreeCashFlowOperatingCashFlowRatio,
            DebtServiceCoverageRatio: ratios.DebtServiceCoverageRatio,
            InterestCoverageRatio: ratios.InterestCoverageRatio,
            ShortTermOperatingCashFlowCoverageRatio: ratios.ShortTermOperatingCashFlowCoverageRatio,
            OperatingCashFlowCoverageRatio: ratios.OperatingCashFlowCoverageRatio,
            CapitalExpenditureCoverageRatio: ratios.CapitalExpenditureCoverageRatio,

            DividendPaidAndCapexCoverageRatio: ratios.DividendPaidAndCapexCoverageRatio,
            DividendPayoutRatio: ratios.DividendPayoutRatio,
            DividendYield: ratios.DividendYield,
            DividendPerShare: ratios.DividendPerShare,

            EnterpriseValue: ratios.EnterpriseValue,
            RevenuePerShare: ratios.RevenuePerShare,
            NetIncomePerShare: ratios.NetIncomePerShare,
            InterestDebtPerShare: ratios.InterestDebtPerShare,
            CashPerShare: ratios.CashPerShare,
            BookValuePerShare: ratios.BookValuePerShare,
            TangibleBookValuePerShare: ratios.TangibleBookValuePerShare,
            ShareholdersEquityPerShare: ratios.ShareholdersEquityPerShare,
            OperatingCashFlowPerShare: ratios.OperatingCashFlowPerShare,
            CapexPerShare: ratios.CapexPerShare,
            FreeCashFlowPerShare: ratios.FreeCashFlowPerShare,

            NetIncomePerEbt: ratios.NetIncomePerEbt,
            EbtPerEbit: ratios.EbtPerEbit,
            PriceToFairValue: ratios.PriceToFairValue,
            DebtToMarketCap: ratios.DebtToMarketCap,
            EffectiveTaxRate: ratios.EffectiveTaxRate,
            EnterpriseValueMultiple: ratios.EnterpriseValueMultiple
        );

        return new GetRatiosTtmResult(true, dto);
    }
}
