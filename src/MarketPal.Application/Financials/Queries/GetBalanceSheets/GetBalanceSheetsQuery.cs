using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetBalanceSheets;

public record GetBalanceSheetsQuery(string Ticker, int Limit, string Period) : IRequest<GetBalanceSheetsResult>;

public record GetBalanceSheetsResult(bool StockFound, bool ValidPeriod, List<BalanceSheetDto> Data);
