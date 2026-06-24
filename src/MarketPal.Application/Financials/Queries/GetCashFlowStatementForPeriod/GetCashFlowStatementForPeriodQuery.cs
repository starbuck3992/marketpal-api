using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetCashFlowStatementForPeriod;

/// <summary>
/// A single cash-flow statement for one fiscal (<paramref name="FiscalYear"/>, <paramref name="Period"/>),
/// with YoY growth vs the same period a year earlier. Same DTO/shape as the batch endpoint.
/// <paramref name="Properties"/> (CSV) narrows the returned fields; default = all.
/// </summary>
public record GetCashFlowStatementForPeriodQuery(string Ticker, int FiscalYear, string Period, string[]? Properties = null)
    : IRequest<GetCashFlowStatementForPeriodResult>;

public record GetCashFlowStatementForPeriodResult(bool StockFound, bool ValidPeriod, CashFlowStatementDto? Data);
