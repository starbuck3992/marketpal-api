using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MarketPal.Domain.Financials;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetAnalystEstimates;

public class GetAnalystEstimatesHandler : IRequestHandler<GetAnalystEstimatesQuery, GetAnalystEstimatesResult>
{
    private readonly IStockRepository _stockRepository;
    private readonly IAnalystEstimateRepository _analystEstimateRepository;
    private readonly IFmpClient _fmpClient;

    public GetAnalystEstimatesHandler(
        IStockRepository stockRepository,
        IAnalystEstimateRepository analystEstimateRepository,
        IFmpClient fmpClient)
    {
        _stockRepository = stockRepository;
        _analystEstimateRepository = analystEstimateRepository;
        _fmpClient = fmpClient;
    }

    private static readonly HashSet<string> ValidPeriods = ["FY", "Q1", "Q2", "Q3", "Q4", "quarter"];

    public async Task<GetAnalystEstimatesResult> Handle(
        GetAnalystEstimatesQuery request, CancellationToken ct)
    {
        if (!ValidPeriods.Contains(request.Period))
            return new GetAnalystEstimatesResult(true, false, []);

        var stock = await _stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetAnalystEstimatesResult(false, true, []);

        // Import annual or quarter from FMP based on requested period
        var fmpPeriod = request.Period == "quarter" || request.Period is "Q1" or "Q2" or "Q3" or "Q4"
            ? "quarter"
            : "annual";

        // FMP limit covers fiscalYearFrom..currentYear (analyst estimates extend into the future too,
        // but FMP returns the most recent N rows ordered by date — fiscalYearFrom anchors how far back we want).
        var years = DateTime.UtcNow.Year - request.FiscalYearFrom + 1;
        var fmpLimit = years * (fmpPeriod == "annual" ? 1 : 4);
        await TryImportFromFmpAsync(stock.Id, request.Ticker, fmpPeriod, fmpLimit, ct);

        // Resolve which DB periods to query
        var dbPeriods = request.Period == "quarter"
            ? new List<string> { "Q1", "Q2", "Q3", "Q4" }
            : new List<string> { request.Period };

        var rows = await _analystEstimateRepository.GetByStockIdAsync(stock.Id, request.FiscalYearFrom, dbPeriods, ct);

        var dtos = rows
            .Select(r => new AnalystEstimateDto(
                Date: r.Date,
                Period: r.Period,
                FiscalYear: r.FiscalYear,
                RevenueLow: r.RevenueLow,
                RevenueHigh: r.RevenueHigh,
                RevenueAvg: r.RevenueAvg,
                EbitdaLow: r.EbitdaLow,
                EbitdaHigh: r.EbitdaHigh,
                EbitdaAvg: r.EbitdaAvg,
                EbitLow: r.EbitLow,
                EbitHigh: r.EbitHigh,
                EbitAvg: r.EbitAvg,
                NetIncomeLow: r.NetIncomeLow,
                NetIncomeHigh: r.NetIncomeHigh,
                NetIncomeAvg: r.NetIncomeAvg,
                // SgaExpenseLow: r.SgaExpenseLow,
                // SgaExpenseHigh: r.SgaExpenseHigh,
                // SgaExpenseAvg: r.SgaExpenseAvg,
                EpsAvg: r.EpsAvg,
                EpsHigh: r.EpsHigh,
                EpsLow: r.EpsLow
                // NumAnalystsRevenue: r.NumAnalystsRevenue,
                // NumAnalystsEps: r.NumAnalystsEps
                ))
            .OrderByDescending(d => d.Date)
            .ToList();

        return new GetAnalystEstimatesResult(true, true, dtos);
    }

    private async Task TryImportFromFmpAsync(Guid stockId, string ticker, string fmpPeriod, int limit, CancellationToken ct)
    {
        try
        {
            var fmpData = await _fmpClient.GetAnalystEstimatesAsync(ticker, fmpPeriod, limit, ct);
            if (fmpData.Count == 0) return;

            var fmpPeriods = fmpData.Select(d => MapPeriod(fmpPeriod, d.Date)).Distinct().ToList();
            var existing = await _analystEstimateRepository.GetByStockIdAndPeriodsAsync(stockId, fmpPeriods, ct);
            var existingKeys = existing
                .Select(e => (e.FiscalYear, e.Period))
                .ToHashSet();

            var toInsert = new List<AnalystEstimate>();

            foreach (var item in fmpData)
            {
                var period = MapPeriod(fmpPeriod, item.Date);
                var fiscalYear = item.Date.Year;
                var key = (fiscalYear, period);
                if (existingKeys.Contains(key)) continue;

                toInsert.Add(new AnalystEstimate
                {
                    Id = Guid.NewGuid(),
                    StockId = stockId,
                    Date = item.Date,
                    Period = period,
                    FiscalYear = fiscalYear,
                    RevenueLow = item.RevenueLow,
                    RevenueHigh = item.RevenueHigh,
                    RevenueAvg = item.RevenueAvg,
                    EbitdaLow = item.EbitdaLow,
                    EbitdaHigh = item.EbitdaHigh,
                    EbitdaAvg = item.EbitdaAvg,
                    EbitLow = item.EbitLow,
                    EbitHigh = item.EbitHigh,
                    EbitAvg = item.EbitAvg,
                    NetIncomeLow = item.NetIncomeLow,
                    NetIncomeHigh = item.NetIncomeHigh,
                    NetIncomeAvg = item.NetIncomeAvg,
                    SgaExpenseLow = item.SgaExpenseLow,
                    SgaExpenseHigh = item.SgaExpenseHigh,
                    SgaExpenseAvg = item.SgaExpenseAvg,
                    EpsAvg = item.EpsAvg,
                    EpsHigh = item.EpsHigh,
                    EpsLow = item.EpsLow,
                    NumAnalystsRevenue = item.NumAnalystsRevenue,
                    NumAnalystsEps = item.NumAnalystsEps,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
            }

            if (toInsert.Count > 0)
            {
                _analystEstimateRepository.AddRange(toInsert);
                await _analystEstimateRepository.SaveChangesAsync(ct);
            }
        }
        catch
        {
            // FMP may not have data for this ticker — silently continue with whatever is in DB
        }
    }

    private static string MapPeriod(string fmpPeriod, DateOnly date)
    {
        if (fmpPeriod == "annual") return "FY";

        return date.Month switch
        {
            3 => "Q1",
            6 => "Q2",
            9 => "Q3",
            12 => "Q4",
            _ => $"Q{(date.Month + 2) / 3}" // fallback for non-standard months
        };
    }
}
