using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetCashFlowStatements;

public record GetCashFlowStatementsQuery(string Ticker, int Limit, string Period) : IRequest<GetCashFlowStatementsResult>;

public record GetCashFlowStatementsResult(bool StockFound, bool ValidPeriod, List<CashFlowStatementDto> Data);
