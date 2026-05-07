using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MarketPal.Domain.Financials;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetRevenueProductSegmentation;

public class GetRevenueProductSegmentationHandler : IRequestHandler<GetRevenueProductSegmentationQuery, GetRevenueProductSegmentationResult>
{
        private readonly IStockRepository _stockRepository;
        private readonly IRevenueProductSegmentationRepository _segmentationRepository;
        private readonly IFmpClient _fmpClient;
    
        public GetRevenueProductSegmentationHandler(
            IStockRepository stockRepository,
            IRevenueProductSegmentationRepository segmentationRepository,
            IFmpClient fmpClient)
        {
            _stockRepository = stockRepository;
            _segmentationRepository = segmentationRepository;
            _fmpClient = fmpClient;
        }
    

    private static readonly HashSet<string> ValidPeriods = ["annual", "quarter"];

    public async Task<GetRevenueProductSegmentationResult> Handle(
        GetRevenueProductSegmentationQuery request, CancellationToken ct)
    {
        var periodLower = request.Period.ToLower();

        if (!ValidPeriods.Contains(periodLower))
            return new GetRevenueProductSegmentationResult(true, false, []);

        var stock = await _stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetRevenueProductSegmentationResult(false, true, []);

        // Always try to import fresh data from FMP
        await TryImportFromFmpAsync(stock.Id, request.Ticker, periodLower, ct);

        // Then read from database
        var periods = periodLower == "quarter"
            ? ["Q1", "Q2", "Q3", "Q4"]
            : new List<string> { "FY" };

        var rows = await _segmentationRepository.GetByStockIdAsync(stock.Id, request.FiscalYearFrom, periods, ct);

        var dtos = rows
            .GroupBy(r => (r.Date, r.Period, r.FiscalYear, r.ReportedCurrency))
            .Select(g => new RevenueProductSegmentationDto(
                Date: g.Key.Date,
                Period: g.Key.Period,
                FiscalYear: g.Key.FiscalYear,
                ReportedCurrency: g.Key.ReportedCurrency,
                Segments: g.Where(r => r.Revenue > 0).ToDictionary(r => r.SegmentName, r => r.Revenue)))
            .OrderByDescending(d => d.Date)
            .ToList();

        return new GetRevenueProductSegmentationResult(true, true, dtos);
    }

    private async Task TryImportFromFmpAsync(Guid stockId, string ticker, string period, CancellationToken ct)
    {
        try
        {
            var fmpData = await _fmpClient.GetRevenueProductSegmentationAsync(ticker, period, ct);
            if (fmpData.Count == 0) return;

            var fmpPeriods = fmpData.Select(d => d.Period).Distinct().ToList();
            var existing = await _segmentationRepository.GetByStockIdAndPeriodsAsync(stockId, fmpPeriods, ct);
            var existingKeys = existing
                .Select(e => (e.FiscalYear, e.Period, e.SegmentName))
                .ToHashSet();

            var toInsert = new List<RevenueProductSegmentation>();

            foreach (var item in fmpData)
            {
                foreach (var (segmentName, revenue) in item.Data)
                {
                    var key = (item.FiscalYear, item.Period, segmentName);
                    if (existingKeys.Contains(key)) continue;

                    toInsert.Add(new RevenueProductSegmentation
                    {
                        Id = Guid.NewGuid(),
                        StockId = stockId,
                        Date = item.Date,
                        Period = item.Period,
                        FiscalYear = item.FiscalYear,
                        ReportedCurrency = item.ReportedCurrency,
                        SegmentName = segmentName,
                        Revenue = revenue,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }
            }

            if (toInsert.Count > 0)
            {
                _segmentationRepository.AddRange(toInsert);
                await _segmentationRepository.SaveChangesAsync(ct);
            }
        }
        catch
        {
            // FMP may not have data for this ticker — silently continue with whatever is in DB
        }
    }
}
