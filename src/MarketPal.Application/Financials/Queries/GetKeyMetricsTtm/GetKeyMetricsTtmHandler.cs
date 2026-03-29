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
            MarketCap: metrics.MarketCap,
            EnterpriseValue: metrics.EnterpriseValue,
            EvToSales: metrics.EvToSales,
            EvToOperatingCashFlow: metrics.EvToOperatingCashFlow,
            EvToFreeCashFlow: metrics.EvToFreeCashFlow,
            EvToEbitda: metrics.EvToEbitda,
            NetDebtToEbitda: metrics.NetDebtToEbitda,

            CurrentRatio: metrics.CurrentRatio,
            IncomeQuality: metrics.IncomeQuality,

            GrahamNumber: metrics.GrahamNumber,
            GrahamNetNet: metrics.GrahamNetNet,

            TaxBurden: metrics.TaxBurden,
            InterestBurden: metrics.InterestBurden,

            WorkingCapital: metrics.WorkingCapital,
            InvestedCapital: metrics.InvestedCapital,

            ReturnOnAssets: metrics.ReturnOnAssets,
            OperatingReturnOnAssets: metrics.OperatingReturnOnAssets,
            ReturnOnTangibleAssets: metrics.ReturnOnTangibleAssets,
            ReturnOnEquity: metrics.ReturnOnEquity,
            ReturnOnInvestedCapital: metrics.ReturnOnInvestedCapital,
            ReturnOnCapitalEmployed: metrics.ReturnOnCapitalEmployed,

            EarningsYield: metrics.EarningsYield,
            FreeCashFlowYield: metrics.FreeCashFlowYield,

            CapexToOperatingCashFlow: metrics.CapexToOperatingCashFlow,
            CapexToDepreciation: metrics.CapexToDepreciation,
            CapexToRevenue: metrics.CapexToRevenue,

            SgaToRevenue: metrics.SgaToRevenue,
            RndToRevenue: metrics.RndToRevenue,
            StockBasedCompensationToRevenue: metrics.StockBasedCompensationToRevenue,
            IntangiblesToTotalAssets: metrics.IntangiblesToTotalAssets,

            AverageReceivables: metrics.AverageReceivables,
            AveragePayables: metrics.AveragePayables,
            AverageInventory: metrics.AverageInventory,

            DaysOfSalesOutstanding: metrics.DaysOfSalesOutstanding,
            DaysOfPayablesOutstanding: metrics.DaysOfPayablesOutstanding,
            DaysOfInventoryOutstanding: metrics.DaysOfInventoryOutstanding,
            OperatingCycle: metrics.OperatingCycle,
            CashConversionCycle: metrics.CashConversionCycle,

            FreeCashFlowToEquity: metrics.FreeCashFlowToEquity,
            FreeCashFlowToFirm: metrics.FreeCashFlowToFirm,

            TangibleAssetValue: metrics.TangibleAssetValue,
            NetCurrentAssetValue: metrics.NetCurrentAssetValue
        );

        return new GetKeyMetricsTtmResult(true, dto);
    }
}
