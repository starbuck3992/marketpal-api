using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetEarningsCalendar;

public record GetEarningsCalendarQuery(
    DateOnly From,
    DateOnly To,
    int Limit,
    IReadOnlyCollection<string>? Tickers)
    : IRequest<List<EarningsCalendarDayDto>>;
