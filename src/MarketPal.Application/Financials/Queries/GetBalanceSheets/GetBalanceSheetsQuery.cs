using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetBalanceSheets;

public record GetBalanceSheetsQuery(string Ticker, int FiscalYearFrom, string Period, string[]? Properties = null)
    : IRequest<GetBalanceSheetsResult>;

public record GetBalanceSheetsResult(bool StockFound, bool ValidPeriod, List<BalanceSheetDto> Data);
