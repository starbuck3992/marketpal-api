using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportStockNews;

public record ImportStockNewsCommand(int Page = 0, int Limit = 100) : IRequest;
