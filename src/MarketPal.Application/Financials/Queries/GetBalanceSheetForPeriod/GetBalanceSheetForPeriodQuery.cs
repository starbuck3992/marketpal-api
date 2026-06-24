using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetBalanceSheetForPeriod;

/// <summary>
/// A single balance sheet for one fiscal (<paramref name="FiscalYear"/>, <paramref name="Period"/>),
/// with YoY growth vs the same period a year earlier. Same DTO/shape as the batch endpoint.
/// <paramref name="Properties"/> (CSV) narrows the returned fields; default = all.
/// </summary>
public record GetBalanceSheetForPeriodQuery(string Ticker, int FiscalYear, string Period, string[]? Properties = null)
    : IRequest<GetBalanceSheetForPeriodResult>;

public record GetBalanceSheetForPeriodResult(bool StockFound, bool ValidPeriod, BalanceSheetDto? Data);
