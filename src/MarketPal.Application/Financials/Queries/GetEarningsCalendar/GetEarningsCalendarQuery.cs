using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetEarningsCalendar;

public record GetEarningsCalendarQuery(
    DateOnly From,
    DateOnly To,
    int Limit,
    bool FavoritesOnly,
    Guid? UserId)
    : IRequest<List<EarningsCalendarDayDto>>;
