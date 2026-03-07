using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportBulkIncomeStatements;

public record ImportBulkIncomeStatementsCommand(int Year, string Period) : IRequest;