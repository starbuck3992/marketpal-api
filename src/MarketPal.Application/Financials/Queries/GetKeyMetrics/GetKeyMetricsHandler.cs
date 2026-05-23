using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MarketPal.Domain.Financials;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetKeyMetrics;

public class GetKeyMetricsHandler(
    IStockRepository stockRepository,
    IKeyMetricsRepository keyMetricsRepository,
    IFmpClient fmpClient)
    : IRequestHandler<GetKeyMetricsQuery, GetKeyMetricsResult>
{
    public async Task<GetKeyMetricsResult> Handle(GetKeyMetricsQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetKeyMetricsResult(false, []);

        var dbPeriods = request.Period == "FY" ? ["FY"] : new List<string> { "Q1", "Q2", "Q3", "Q4" };

        // FMP is called on every request (no Hash-based diffing for these tables yet).
        // years covers fiscalYearFrom..currentYear; +1 for YoY pairing of the oldest visible row.
        var years = DateTime.UtcNow.Year - request.FiscalYearFrom + 1;
        var fmpLimit = (years + 1) * (request.Period == "FY" ? 1 : 4);
        var fmpPeriod = request.Period == "FY" ? "annual" : "quarter";
        await ImportFromFmp(request.Ticker, stock.Id, fmpPeriod, fmpLimit, ct);

        // Fetch one extra year (older) so YoY can pair the oldest visible row.
        var metrics = await keyMetricsRepository.GetByStockIdAsync(stock.Id, dbPeriods, request.FiscalYearFrom - 1, ct);

        var dtos = YoyGrowthCalculator.WithGrowth(
            metrics,
            m => new KeyMetricsDto(
            Date: m.Date,
            FiscalYear: m.FiscalYear,
            Period: m.Period,
            ReportedCurrency: m.ReportedCurrency,
            MarketCap: m.MarketCap,
            EnterpriseValue: m.EnterpriseValue,
            EvToSales: m.EvToSales,
            EvToOperatingCashFlow: m.EvToOperatingCashFlow,
            EvToFreeCashFlow: m.EvToFreeCashFlow,
            EvToEbitda: m.EvToEbitda,
            NetDebtToEbitda: m.NetDebtToEbitda,
            CurrentRatio: m.CurrentRatio,
            IncomeQuality: m.IncomeQuality,
            GrahamNumber: m.GrahamNumber,
            GrahamNetNet: m.GrahamNetNet,
            TaxBurden: m.TaxBurden,
            InterestBurden: m.InterestBurden,
            WorkingCapital: m.WorkingCapital,
            InvestedCapital: m.InvestedCapital,
            ReturnOnAssets: m.ReturnOnAssets,
            OperatingReturnOnAssets: m.OperatingReturnOnAssets,
            ReturnOnTangibleAssets: m.ReturnOnTangibleAssets,
            ReturnOnEquity: m.ReturnOnEquity,
            ReturnOnInvestedCapital: m.ReturnOnInvestedCapital,
            ReturnOnCapitalEmployed: m.ReturnOnCapitalEmployed,
            EarningsYield: m.EarningsYield,
            FreeCashFlowYield: m.FreeCashFlowYield,
            CapexToOperatingCashFlow: m.CapexToOperatingCashFlow,
            CapexToDepreciation: m.CapexToDepreciation,
            CapexToRevenue: m.CapexToRevenue,
            SgaToRevenue: m.SgaToRevenue,
            RndToRevenue: m.RndToRevenue,
            StockBasedCompensationToRevenue: m.StockBasedCompensationToRevenue,
            IntangiblesToTotalAssets: m.IntangiblesToTotalAssets,
            AverageReceivables: m.AverageReceivables,
            AveragePayables: m.AveragePayables,
            AverageInventory: m.AverageInventory,
            DaysOfSalesOutstanding: m.DaysOfSalesOutstanding,
            DaysOfPayablesOutstanding: m.DaysOfPayablesOutstanding,
            DaysOfInventoryOutstanding: m.DaysOfInventoryOutstanding,
            OperatingCycle: m.OperatingCycle,
            CashConversionCycle: m.CashConversionCycle,
            FreeCashFlowToEquity: m.FreeCashFlowToEquity,
            FreeCashFlowToFirm: m.FreeCashFlowToFirm,
            TangibleAssetValue: m.TangibleAssetValue,
            NetCurrentAssetValue: m.NetCurrentAssetValue
        ),
            m => m.FiscalYear,
            m => m.Period,
            request.FiscalYearFrom);

        PropertyFilter.Apply(dtos, PropertyFilter.Normalize(request.Properties));

        return new GetKeyMetricsResult(true, dtos);
    }

    private async Task ImportFromFmp(string ticker, Guid stockId, string fmpPeriod, int limit, CancellationToken ct)
    {
        var items = await fmpClient.GetKeyMetricsAsync(ticker, limit: limit, period: fmpPeriod, ct: ct);
        if (items.Count == 0) return;

        var existingKeys = await keyMetricsRepository.GetExistingKeysAsync(stockId, ct);
        var now = DateTime.UtcNow;

        var toInsert = items
            .DistinctBy(i => (i.Symbol, i.FiscalYear, i.Period))
            .Where(i => !existingKeys.Contains((stockId, i.FiscalYear, i.Period)))
            .Select(i => new KeyMetrics
            {
                Id = Guid.NewGuid(),
                StockId = stockId,
                Date = DateTime.SpecifyKind(i.Date, DateTimeKind.Utc),
                FiscalYear = i.FiscalYear,
                Period = i.Period,
                ReportedCurrency = i.ReportedCurrency,
                MarketCap = i.MarketCap,
                EnterpriseValue = i.EnterpriseValue,
                EvToSales = i.EvToSales,
                EvToOperatingCashFlow = i.EvToOperatingCashFlow,
                EvToFreeCashFlow = i.EvToFreeCashFlow,
                EvToEbitda = i.EvToEbitda,
                NetDebtToEbitda = i.NetDebtToEbitda,
                CurrentRatio = i.CurrentRatio,
                IncomeQuality = i.IncomeQuality,
                GrahamNumber = i.GrahamNumber,
                GrahamNetNet = i.GrahamNetNet,
                TaxBurden = i.TaxBurden,
                InterestBurden = i.InterestBurden,
                WorkingCapital = i.WorkingCapital,
                InvestedCapital = i.InvestedCapital,
                ReturnOnAssets = i.ReturnOnAssets,
                OperatingReturnOnAssets = i.OperatingReturnOnAssets,
                ReturnOnTangibleAssets = i.ReturnOnTangibleAssets,
                ReturnOnEquity = i.ReturnOnEquity,
                ReturnOnInvestedCapital = i.ReturnOnInvestedCapital,
                ReturnOnCapitalEmployed = i.ReturnOnCapitalEmployed,
                EarningsYield = i.EarningsYield,
                FreeCashFlowYield = i.FreeCashFlowYield,
                CapexToOperatingCashFlow = i.CapexToOperatingCashFlow,
                CapexToDepreciation = i.CapexToDepreciation,
                CapexToRevenue = i.CapexToRevenue,
                SgaToRevenue = i.SgaToRevenue,
                RndToRevenue = i.RndToRevenue,
                StockBasedCompensationToRevenue = i.StockBasedCompensationToRevenue,
                IntangiblesToTotalAssets = i.IntangiblesToTotalAssets,
                AverageReceivables = i.AverageReceivables,
                AveragePayables = i.AveragePayables,
                AverageInventory = i.AverageInventory,
                DaysOfSalesOutstanding = i.DaysOfSalesOutstanding,
                DaysOfPayablesOutstanding = i.DaysOfPayablesOutstanding,
                DaysOfInventoryOutstanding = i.DaysOfInventoryOutstanding,
                OperatingCycle = i.OperatingCycle,
                CashConversionCycle = i.CashConversionCycle,
                FreeCashFlowToEquity = i.FreeCashFlowToEquity,
                FreeCashFlowToFirm = i.FreeCashFlowToFirm,
                TangibleAssetValue = i.TangibleAssetValue,
                NetCurrentAssetValue = i.NetCurrentAssetValue,
                CreatedAt = now,
                UpdatedAt = now
            }).ToList();

        if (toInsert.Count == 0) return;

        keyMetricsRepository.AddRange(toInsert);
        await keyMetricsRepository.SaveChangesAsync(ct);
    }
}
