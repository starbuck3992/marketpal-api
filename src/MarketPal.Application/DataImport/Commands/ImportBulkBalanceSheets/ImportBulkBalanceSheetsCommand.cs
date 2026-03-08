using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportBulkBalanceSheets;

public record ImportBulkBalanceSheetsCommand(int Year, string Period) : IRequest;
