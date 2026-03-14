using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetKeyMetricsTtm;

public class GetKeyMetricsTtmHandler(
    IStockRepository stockRepository,
    IKeyMetricsTtmRepository keyMetricsTtmRepository)
    : IRequestHandler<GetKeyMetricsTtmQuery, GetKeyMetricsTtmResult>
{
    public async Task<GetKeyMetricsTtmResult> Handle(GetKeyMetricsTtmQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetKeyMetricsTtmResult(false, null);

        var metrics = await keyMetricsTtmRepository.GetByStockIdAsync(stock.Id, ct);
        if (metrics is null)
            return new GetKeyMetricsTtmResult(true, null);

        var dto = new KeyMetricsTtmDto(
            RevenuePerShare: metrics.RevenuePerShare,
            NetIncomePerShare: metrics.NetIncomePerShare,
            OperatingCashFlowPerShare: metrics.OperatingCashFlowPerShare,
            FreeCashFlowPerShare: metrics.FreeCashFlowPerShare,
            CashPerShare: metrics.CashPerShare,
            BookValuePerShare: metrics.BookValuePerShare,
            TangibleBookValuePerShare: metrics.TangibleBookValuePerShare,
            ShareholdersEquityPerShare: metrics.ShareholdersEquityPerShare,
            InterestDebtPerShare: metrics.InterestDebtPerShare,
            CapexPerShare: metrics.CapexPerShare,

            PeRatio: metrics.PeRatio,
            PriceToSalesRatio: metrics.PriceToSalesRatio,
            PbRatio: metrics.PbRatio,
            PtbRatio: metrics.PtbRatio,
            EvToSales: metrics.EvToSales,
            EnterpriseValueOverEbitda: metrics.EnterpriseValueOverEbitda,
            EvToOperatingCashFlow: metrics.EvToOperatingCashFlow,
            EvToFreeCashFlow: metrics.EvToFreeCashFlow,
            PocfRatio: metrics.PocfRatio,
            PfcfRatio: metrics.PfcfRatio,

            EarningsYield: metrics.EarningsYield,
            FreeCashFlowYield: metrics.FreeCashFlowYield,
            DividendYield: metrics.DividendYield,
            PayoutRatio: metrics.PayoutRatio,

            Roic: metrics.Roic,
            ReturnOnTangibleAssets: metrics.ReturnOnTangibleAssets,
            Roe: metrics.Roe,
            IncomeQuality: metrics.IncomeQuality,

            DebtToEquity: metrics.DebtToEquity,
            DebtToAssets: metrics.DebtToAssets,
            NetDebtToEbitda: metrics.NetDebtToEbitda,
            CurrentRatio: metrics.CurrentRatio,
            InterestCoverage: metrics.InterestCoverage,

            DaysSalesOutstanding: metrics.DaysSalesOutstanding,
            DaysPayablesOutstanding: metrics.DaysPayablesOutstanding,
            DaysOfInventoryOnHand: metrics.DaysOfInventoryOnHand,
            ReceivablesTurnover: metrics.ReceivablesTurnover,
            PayablesTurnover: metrics.PayablesTurnover,
            InventoryTurnover: metrics.InventoryTurnover,

            MarketCap: metrics.MarketCap,
            EnterpriseValue: metrics.EnterpriseValue,
            WorkingCapital: metrics.WorkingCapital,
            TangibleAssetValue: metrics.TangibleAssetValue,
            NetCurrentAssetValue: metrics.NetCurrentAssetValue,
            GrahamNumber: metrics.GrahamNumber,
            GrahamNetNet: metrics.GrahamNetNet
        );

        return new GetKeyMetricsTtmResult(true, dto);
    }
}
