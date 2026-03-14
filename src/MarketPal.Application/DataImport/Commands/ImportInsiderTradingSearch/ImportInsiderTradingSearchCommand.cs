using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportInsiderTradingSearch;

public record ImportInsiderTradingSearchCommand(string Symbol, int Page = 0, int Limit = 100) : IRequest;
