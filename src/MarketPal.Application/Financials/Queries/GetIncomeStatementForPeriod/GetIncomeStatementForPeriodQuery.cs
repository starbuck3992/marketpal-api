using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetIncomeStatementForPeriod;

/// <summary>
/// A single income statement for one fiscal (<paramref name="FiscalYear"/>, <paramref name="Period"/>),
/// with YoY growth computed against the same period one year earlier. Same DTO/shape as the batch
/// endpoint — intended for the earnings → report detail view. <paramref name="Properties"/> (CSV)
/// narrows the returned fields; default = all.
/// </summary>
public record GetIncomeStatementForPeriodQuery(string Ticker, int FiscalYear, string Period, string[]? Properties = null)
    : IRequest<GetIncomeStatementForPeriodResult>;

public record GetIncomeStatementForPeriodResult(bool StockFound, bool ValidPeriod, IncomeStatementDto? Data);
