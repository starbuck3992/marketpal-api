using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportInsiderTradingLatest;

public record ImportInsiderTradingLatestCommand(int Page = 0, int Limit = 100) : IRequest;
