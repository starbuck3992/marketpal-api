using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetHistoricalPrice;

public record GetHistoricalPriceQuery(string Ticker, string From, string To) : IRequest<GetHistoricalPriceResult>;

public record GetHistoricalPriceResult(bool StockFound, List<HistoricalPriceDto> Data);
