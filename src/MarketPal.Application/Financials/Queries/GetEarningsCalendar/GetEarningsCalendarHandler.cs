using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetEarningsCalendar;

public class GetEarningsCalendarHandler(
    IEarningsCalendarRepository earningsCalendarRepository)
    : IRequestHandler<GetEarningsCalendarQuery, List<EarningsCalendarDto>>
{
    public async Task<List<EarningsCalendarDto>> Handle(
        GetEarningsCalendarQuery request, CancellationToken ct)
    {
        var rows = await earningsCalendarRepository.GetByDateRangeAsync(request.From, request.To, ct);

        return rows
            .Select(r => new EarningsCalendarDto(
                Ticker: r.Stock.Ticker,
                StockName: r.Stock.Name,
                Date: r.Date,
                EpsActual: r.EpsActual,
                EpsEstimated: r.EpsEstimated,
                RevenueActual: r.RevenueActual,
                RevenueEstimated: r.RevenueEstimated,
                AnnouncementTime: r.AnnouncementTime))
            .ToList();
    }
}
