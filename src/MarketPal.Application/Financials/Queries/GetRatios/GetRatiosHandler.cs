using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MarketPal.Domain.Financials;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetRatios;

public class GetRatiosHandler(
    IStockRepository stockRepository,
    IRatiosRepository ratiosRepository,
    IFmpClient fmpClient)
    : IRequestHandler<GetRatiosQuery, GetRatiosResult>
{
    public async Task<GetRatiosResult> Handle(GetRatiosQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetRatiosResult(false, []);

        var dbPeriods = request.Period == "FY" ? ["FY"] : new List<string> { "Q1", "Q2", "Q3", "Q4" };

        // FMP is called on every request (no Hash-based diffing for these tables yet).
        // years covers fiscalYearFrom..currentYear; +1 for YoY pairing of the oldest visible row.
        var years = DateTime.UtcNow.Year - request.FiscalYearFrom + 1;
        var fmpLimit = (years + 1) * (request.Period == "FY" ? 1 : 4);
        var fmpPeriod = request.Period == "FY" ? "annual" : "quarter";
        await ImportFromFmp(request.Ticker, stock.Id, fmpPeriod, fmpLimit, ct);

        // Fetch one extra year (older) so YoY can pair the oldest visible row.
        var ratios = await ratiosRepository.GetByStockIdAsync(stock.Id, dbPeriods, request.FiscalYearFrom - 1, ct);

        var dtos = YoyGrowthCalculator.WithGrowth(
            ratios,
            r => new RatiosDto(
            Date: r.Date,
            FiscalYear: r.FiscalYear,
            Period: r.Period,
            ReportedCurrency: r.ReportedCurrency,
            GrossProfitMargin: r.GrossProfitMargin,
            EbitMargin: r.EbitMargin,
            EbitdaMargin: r.EbitdaMargin,
            OperatingProfitMargin: r.OperatingProfitMargin,
            PretaxProfitMargin: r.PretaxProfitMargin,
            ContinuousOperationsProfitMargin: r.ContinuousOperationsProfitMargin,
            NetProfitMargin: r.NetProfitMargin,
            BottomLineProfitMargin: r.BottomLineProfitMargin,
            ReceivablesTurnover: r.ReceivablesTurnover,
            PayablesTurnover: r.PayablesTurnover,
            InventoryTurnover: r.InventoryTurnover,
            FixedAssetTurnover: r.FixedAssetTurnover,
            AssetTurnover: r.AssetTurnover,
            CurrentRatio: r.CurrentRatio,
            QuickRatio: r.QuickRatio,
            SolvencyRatio: r.SolvencyRatio,
            CashRatio: r.CashRatio,
            PriceToEarningsRatio: r.PriceToEarningsRatio,
            PriceToEarningsGrowthRatio: r.PriceToEarningsGrowthRatio,
            // ForwardPriceToEarningsGrowthRatio: r.ForwardPriceToEarningsGrowthRatio,
            PriceToBookRatio: r.PriceToBookRatio,
            PriceToSalesRatio: r.PriceToSalesRatio,
            PriceToFreeCashFlowRatio: r.PriceToFreeCashFlowRatio,
            PriceToOperatingCashFlowRatio: r.PriceToOperatingCashFlowRatio,
            DebtToAssetsRatio: r.DebtToAssetsRatio,
            DebtToEquityRatio: r.DebtToEquityRatio,
            DebtToCapitalRatio: r.DebtToCapitalRatio,
            LongTermDebtToCapitalRatio: r.LongTermDebtToCapitalRatio,
            FinancialLeverageRatio: r.FinancialLeverageRatio,
            WorkingCapitalTurnoverRatio: r.WorkingCapitalTurnoverRatio,
            OperatingCashFlowRatio: r.OperatingCashFlowRatio,
            OperatingCashFlowSalesRatio: r.OperatingCashFlowSalesRatio,
            FreeCashFlowOperatingCashFlowRatio: r.FreeCashFlowOperatingCashFlowRatio,
            DebtServiceCoverageRatio: r.DebtServiceCoverageRatio,
            InterestCoverageRatio: r.InterestCoverageRatio,
            ShortTermOperatingCashFlowCoverageRatio: r.ShortTermOperatingCashFlowCoverageRatio,
            OperatingCashFlowCoverageRatio: r.OperatingCashFlowCoverageRatio,
            CapitalExpenditureCoverageRatio: r.CapitalExpenditureCoverageRatio,
            DividendPaidAndCapexCoverageRatio: r.DividendPaidAndCapexCoverageRatio,
            DividendPayoutRatio: r.DividendPayoutRatio,
            DividendYield: r.DividendYield,
            DividendYieldPercentage: r.DividendYieldPercentage,
            RevenuePerShare: r.RevenuePerShare,
            NetIncomePerShare: r.NetIncomePerShare,
            InterestDebtPerShare: r.InterestDebtPerShare,
            CashPerShare: r.CashPerShare,
            BookValuePerShare: r.BookValuePerShare,
            TangibleBookValuePerShare: r.TangibleBookValuePerShare,
            ShareholdersEquityPerShare: r.ShareholdersEquityPerShare,
            OperatingCashFlowPerShare: r.OperatingCashFlowPerShare,
            CapexPerShare: r.CapexPerShare,
            FreeCashFlowPerShare: r.FreeCashFlowPerShare,
            NetIncomePerEbt: r.NetIncomePerEbt,
            EbtPerEbit: r.EbtPerEbit,
            PriceToFairValue: r.PriceToFairValue,
            DebtToMarketCap: r.DebtToMarketCap,
            EffectiveTaxRate: r.EffectiveTaxRate,
            EnterpriseValueMultiple: r.EnterpriseValueMultiple
        ),
            r => r.FiscalYear,
            r => r.Period,
            request.FiscalYearFrom);

        PropertyFilter.Apply(dtos, PropertyFilter.Normalize(request.Properties));

        return new GetRatiosResult(true, dtos);
    }

    private async Task ImportFromFmp(string ticker, Guid stockId, string fmpPeriod, int limit, CancellationToken ct)
    {
        var items = await fmpClient.GetRatiosAsync(ticker, limit: limit, period: fmpPeriod, ct: ct);
        if (items.Count == 0) return;

        var existingKeys = await ratiosRepository.GetExistingKeysAsync(stockId, ct);
        var now = DateTime.UtcNow;

        var toInsert = items
            .DistinctBy(i => (i.Symbol, i.FiscalYear, i.Period))
            .Where(i => !existingKeys.Contains((stockId, i.FiscalYear, i.Period)))
            .Select(i => new Ratios
            {
                Id = Guid.NewGuid(),
                StockId = stockId,
                Date = DateTime.SpecifyKind(i.Date, DateTimeKind.Utc),
                FiscalYear = i.FiscalYear,
                Period = i.Period,
                ReportedCurrency = i.ReportedCurrency,
                GrossProfitMargin = i.GrossProfitMargin,
                EbitMargin = i.EbitMargin,
                EbitdaMargin = i.EbitdaMargin,
                OperatingProfitMargin = i.OperatingProfitMargin,
                PretaxProfitMargin = i.PretaxProfitMargin,
                ContinuousOperationsProfitMargin = i.ContinuousOperationsProfitMargin,
                NetProfitMargin = i.NetProfitMargin,
                BottomLineProfitMargin = i.BottomLineProfitMargin,
                ReceivablesTurnover = i.ReceivablesTurnover,
                PayablesTurnover = i.PayablesTurnover,
                InventoryTurnover = i.InventoryTurnover,
                FixedAssetTurnover = i.FixedAssetTurnover,
                AssetTurnover = i.AssetTurnover,
                CurrentRatio = i.CurrentRatio,
                QuickRatio = i.QuickRatio,
                SolvencyRatio = i.SolvencyRatio,
                CashRatio = i.CashRatio,
                PriceToEarningsRatio = i.PriceToEarningsRatio,
                PriceToEarningsGrowthRatio = i.PriceToEarningsGrowthRatio,
                ForwardPriceToEarningsGrowthRatio = i.ForwardPriceToEarningsGrowthRatio,
                PriceToBookRatio = i.PriceToBookRatio,
                PriceToSalesRatio = i.PriceToSalesRatio,
                PriceToFreeCashFlowRatio = i.PriceToFreeCashFlowRatio,
                PriceToOperatingCashFlowRatio = i.PriceToOperatingCashFlowRatio,
                DebtToAssetsRatio = i.DebtToAssetsRatio,
                DebtToEquityRatio = i.DebtToEquityRatio,
                DebtToCapitalRatio = i.DebtToCapitalRatio,
                LongTermDebtToCapitalRatio = i.LongTermDebtToCapitalRatio,
                FinancialLeverageRatio = i.FinancialLeverageRatio,
                WorkingCapitalTurnoverRatio = i.WorkingCapitalTurnoverRatio,
                OperatingCashFlowRatio = i.OperatingCashFlowRatio,
                OperatingCashFlowSalesRatio = i.OperatingCashFlowSalesRatio,
                FreeCashFlowOperatingCashFlowRatio = i.FreeCashFlowOperatingCashFlowRatio,
                DebtServiceCoverageRatio = i.DebtServiceCoverageRatio,
                InterestCoverageRatio = i.InterestCoverageRatio,
                ShortTermOperatingCashFlowCoverageRatio = i.ShortTermOperatingCashFlowCoverageRatio,
                OperatingCashFlowCoverageRatio = i.OperatingCashFlowCoverageRatio,
                CapitalExpenditureCoverageRatio = i.CapitalExpenditureCoverageRatio,
                DividendPaidAndCapexCoverageRatio = i.DividendPaidAndCapexCoverageRatio,
                DividendPayoutRatio = i.DividendPayoutRatio,
                DividendYield = i.DividendYield,
                DividendYieldPercentage = i.DividendYieldPercentage,
                RevenuePerShare = i.RevenuePerShare,
                NetIncomePerShare = i.NetIncomePerShare,
                InterestDebtPerShare = i.InterestDebtPerShare,
                CashPerShare = i.CashPerShare,
                BookValuePerShare = i.BookValuePerShare,
                TangibleBookValuePerShare = i.TangibleBookValuePerShare,
                ShareholdersEquityPerShare = i.ShareholdersEquityPerShare,
                OperatingCashFlowPerShare = i.OperatingCashFlowPerShare,
                CapexPerShare = i.CapexPerShare,
                FreeCashFlowPerShare = i.FreeCashFlowPerShare,
                NetIncomePerEbt = i.NetIncomePerEbt,
                EbtPerEbit = i.EbtPerEbit,
                PriceToFairValue = i.PriceToFairValue,
                DebtToMarketCap = i.DebtToMarketCap,
                EffectiveTaxRate = i.EffectiveTaxRate,
                EnterpriseValueMultiple = i.EnterpriseValueMultiple,
                CreatedAt = now,
                UpdatedAt = now
            }).ToList();

        if (toInsert.Count == 0) return;

        ratiosRepository.AddRange(toInsert);
        await ratiosRepository.SaveChangesAsync(ct);
    }
}
