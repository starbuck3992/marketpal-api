using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetIncomeStatements;

public record GetIncomeStatementsQuery(string Ticker, int Limit, string Period) : IRequest<GetIncomeStatementsResult>;

public record GetIncomeStatementsResult(bool StockFound, bool ValidPeriod, List<IncomeStatementDto> Data);
