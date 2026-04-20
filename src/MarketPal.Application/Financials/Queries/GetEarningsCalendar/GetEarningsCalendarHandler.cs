using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MarketPal.Domain.Financials;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetEarningsCalendar;

public class GetEarningsCalendarHandler(
    IEarningsCalendarRepository earningsCalendarRepository,
    IFavoriteStockRepository favoriteStockRepository)
    : IRequestHandler<GetEarningsCalendarQuery, List<EarningsCalendarDayDto>>
{
    public async Task<List<EarningsCalendarDayDto>> Handle(
        GetEarningsCalendarQuery request, CancellationToken ct)
    {
        IEnumerable<Guid>? stockIds = null;
        if (request.FavoritesOnly)
        {
            if (!request.UserId.HasValue)
                return [];

            var favoriteIds = await favoriteStockRepository
                .GetFavoriteStockIdsAsync(request.UserId.Value, ct);
            if (favoriteIds.Count == 0)
                return [];

            stockIds = favoriteIds;
        }

        var rows = await earningsCalendarRepository.GetByDateRangeAsync(
            request.From, request.To, stockIds, ct);

        return rows
            .GroupBy(r => r.Date)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                // Dedupe in two steps to remove all same-company duplicates while keeping
                // uniquely-listed foreign stocks visible (2408.TW stays as "2408").
                //
                // Step 1 — dedupe by ISIN: collapses cross-exchange listings with different
                // ticker symbols (e.g. FAST + 0IKW.L + FAS.DE share ISIN US3119001044).
                //
                // Step 2 — dedupe by base ticker (strip .XX / -YY): collapses share-class
                // variants that have different ISINs but share a company root (e.g. GS + GS-PA + GS-PD).
                //
                // Within each group the representative is picked: USD > highest USD MarketCap.
                var byIsin = g
                    .GroupBy(r => !string.IsNullOrEmpty(r.Stock.Isin) ? r.Stock.Isin! : r.Stock.Ticker)
                    .Select(PickRepresentative);

                var deduped = byIsin
                    .GroupBy(r => BaseTicker(r.Stock.Ticker))
                    .Select(PickRepresentative)
                    .ToList();

                return new EarningsCalendarDayDto(
                    Date: g.Key,
                    TotalCount: deduped.Count,
                    Earnings: deduped
                        .OrderByDescending(UsdMarketCap)
                        .Take(request.Limit)
                        .Select(r => new EarningsCalendarDto(
                            Ticker: r.Stock.Ticker,
                            StockName: r.Stock.Name,
                            Date: r.Date,
                            EpsActual: r.EpsActual,
                            EpsEstimated: r.EpsEstimated,
                            RevenueActual: r.RevenueActual,
                            RevenueEstimated: r.RevenueEstimated,
                            AnnouncementTime: r.AnnouncementTime))
                        .ToList());
            })
            .ToList();
    }

    private static decimal UsdMarketCap(EarningsCalendar r) =>
        CurrencyToUsdConverter.ToUsd(r.Stock.Quote?.MarketCap ?? 0m, r.Stock.Currency);

    private static string BaseTicker(string ticker) => ticker.Split(['.', '-'])[0];

    private static EarningsCalendar PickRepresentative(IGrouping<string, EarningsCalendar> group) =>
        group
            .OrderByDescending(r => !r.Stock.Ticker.Contains('.') && !r.Stock.Ticker.Contains('-'))
            .ThenByDescending(UsdMarketCap)
            .ThenByDescending(r => r.Stock.Currency == "USD")
            .First();
}
