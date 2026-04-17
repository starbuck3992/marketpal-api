namespace MarketPal.Application.Financials.Dtos;

public record EarningsCalendarDayDto(
    DateOnly Date,
    int TotalCount,
    List<EarningsCalendarDto> Earnings);
