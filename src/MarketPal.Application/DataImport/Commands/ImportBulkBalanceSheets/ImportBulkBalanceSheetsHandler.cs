using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Application.Common.Models.FmpClient;
using MarketPal.Domain.Financials;
using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportBulkBalanceSheets;

public class ImportBulkBalanceSheetsHandler : IRequestHandler<ImportBulkBalanceSheetsCommand>
{
    private readonly IFmpClient _fmpClient;
    private readonly IStockRepository _stockRepository;
    private readonly IBalanceSheetRepository _balanceSheetRepository;

    public ImportBulkBalanceSheetsHandler(
        IFmpClient fmpClient,
        IStockRepository stockRepository,
        IBalanceSheetRepository balanceSheetRepository)
    {
        _fmpClient = fmpClient;
        _stockRepository = stockRepository;
        _balanceSheetRepository = balanceSheetRepository;
    }

    public async Task Handle(ImportBulkBalanceSheetsCommand request, CancellationToken ct)
    {
        var statements = await _fmpClient.GetBulkBalanceSheetsAsync(request.Year, request.Period, ct);

        if (statements.Count == 0)
            return;

        var tickers = statements.Select(s => s.Symbol.ToUpper()).Distinct().ToList();
        var stocks = await _stockRepository.GetByTickersAsync(tickers, ct);
        var stockByTicker = stocks.ToDictionary(s => s.Ticker.ToUpper());

        var matched = statements
            .Where(s => stockByTicker.ContainsKey(s.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
            return;

        var stockIds = matched.Select(s => stockByTicker[s.Symbol.ToUpper()].Id).Distinct().ToList();
        var dbPeriods = PeriodMapper.ToDbPeriods(request.Period);
        var existing = await _balanceSheetRepository.GetByStockIdsAndPeriodsAsync(
            stockIds, request.Year, dbPeriods, ct);
        var existingKeys = existing.Select(e => (e.StockId, e.FiscalYear, e.Period)).ToHashSet();

        var toInsert = new List<BalanceSheet>();

        foreach (var data in matched)
        {
            var stock = stockByTicker[data.Symbol.ToUpper()];
            var key = (stock.Id, data.FiscalYear, data.Period);

            if (existingKeys.Contains(key))
                continue;

            toInsert.Add(CreateEntity(data, stock.Id));
        }

        if (toInsert.Count == 0)
            return;

        _balanceSheetRepository.AddRange(toInsert);
        await _balanceSheetRepository.SaveChangesAsync(ct);
    }

    private static BalanceSheet CreateEntity(FmpBalanceSheetData data, Guid stockId) => new()
    {
        Id = Guid.NewGuid(),
        StockId = stockId,
        Date = data.Date,
        Period = data.Period,
        FiscalYear = data.FiscalYear,
        ReportedCurrency = data.ReportedCurrency,
        FilingDate = data.FilingDate,
        AcceptedDate = DateTime.SpecifyKind(data.AcceptedDate, DateTimeKind.Utc),
        Cik = data.Cik,
        CashAndCashEquivalents = data.CashAndCashEquivalents,
        ShortTermInvestments = data.ShortTermInvestments,
        CashAndShortTermInvestments = data.CashAndShortTermInvestments,
        NetReceivables = data.NetReceivables,
        AccountsReceivables = data.AccountsReceivables,
        OtherReceivables = data.OtherReceivables,
        Inventory = data.Inventory,
        Prepaids = data.Prepaids,
        OtherCurrentAssets = data.OtherCurrentAssets,
        TotalCurrentAssets = data.TotalCurrentAssets,
        PropertyPlantEquipmentNet = data.PropertyPlantEquipmentNet,
        Goodwill = data.Goodwill,
        IntangibleAssets = data.IntangibleAssets,
        GoodwillAndIntangibleAssets = data.GoodwillAndIntangibleAssets,
        LongTermInvestments = data.LongTermInvestments,
        TaxAssets = data.TaxAssets,
        OtherNonCurrentAssets = data.OtherNonCurrentAssets,
        TotalNonCurrentAssets = data.TotalNonCurrentAssets,
        OtherAssets = data.OtherAssets,
        TotalAssets = data.TotalAssets,
        TotalPayables = data.TotalPayables,
        AccountPayables = data.AccountPayables,
        OtherPayables = data.OtherPayables,
        AccruedExpenses = data.AccruedExpenses,
        ShortTermDebt = data.ShortTermDebt,
        CapitalLeaseObligationsCurrent = data.CapitalLeaseObligationsCurrent,
        TaxPayables = data.TaxPayables,
        DeferredRevenue = data.DeferredRevenue,
        OtherCurrentLiabilities = data.OtherCurrentLiabilities,
        TotalCurrentLiabilities = data.TotalCurrentLiabilities,
        LongTermDebt = data.LongTermDebt,
        CapitalLeaseObligationsNonCurrent = data.CapitalLeaseObligationsNonCurrent,
        DeferredRevenueNonCurrent = data.DeferredRevenueNonCurrent,
        DeferredTaxLiabilitiesNonCurrent = data.DeferredTaxLiabilitiesNonCurrent,
        OtherNonCurrentLiabilities = data.OtherNonCurrentLiabilities,
        TotalNonCurrentLiabilities = data.TotalNonCurrentLiabilities,
        OtherLiabilities = data.OtherLiabilities,
        CapitalLeaseObligations = data.CapitalLeaseObligations,
        TotalLiabilities = data.TotalLiabilities,
        TreasuryStock = data.TreasuryStock,
        PreferredStock = data.PreferredStock,
        CommonStock = data.CommonStock,
        RetainedEarnings = data.RetainedEarnings,
        AdditionalPaidInCapital = data.AdditionalPaidInCapital,
        AccumulatedOtherComprehensiveIncomeLoss = data.AccumulatedOtherComprehensiveIncomeLoss,
        OtherTotalStockholdersEquity = data.OtherTotalStockholdersEquity,
        TotalStockholdersEquity = data.TotalStockholdersEquity,
        TotalEquity = data.TotalEquity,
        MinorityInterest = data.MinorityInterest,
        TotalLiabilitiesAndTotalEquity = data.TotalLiabilitiesAndTotalEquity,
        TotalInvestments = data.TotalInvestments,
        TotalDebt = data.TotalDebt,
        NetDebt = data.NetDebt,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };
}
