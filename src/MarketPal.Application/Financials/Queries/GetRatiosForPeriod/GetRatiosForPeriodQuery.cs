using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetRatiosForPeriod;

/// <summary>
/// Ratios for one fiscal (<paramref name="FiscalYear"/>, <paramref name="Period"/>), with YoY growth
/// vs the same period a year earlier. Same DTO/shape as the batch endpoint (which imports the data
/// from FMP on demand). <paramref name="Properties"/> (CSV) narrows the returned fields; default = all.
/// </summary>
public record GetRatiosForPeriodQuery(string Ticker, int FiscalYear, string Period, string[]? Properties = null)
    : IRequest<GetRatiosForPeriodResult>;

public record GetRatiosForPeriodResult(bool StockFound, bool ValidPeriod, RatiosDto? Data);
