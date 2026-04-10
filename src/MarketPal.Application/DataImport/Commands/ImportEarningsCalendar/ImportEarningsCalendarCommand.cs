using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportEarningsCalendar;

public record ImportEarningsCalendarCommand(DateOnly From, DateOnly To) : IRequest;
