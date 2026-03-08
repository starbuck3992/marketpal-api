using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportBulkCashFlowStatements;

public record ImportBulkCashFlowStatementsCommand(int Year, string Period) : IRequest;
