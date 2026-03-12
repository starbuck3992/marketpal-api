using MarketPal.Application.News.Dtos;
using MediatR;

namespace MarketPal.Application.News.Queries.GetStockNews;

public record GetStockNewsQuery(string Ticker, int Limit, int Page) : IRequest<GetStockNewsResult>;

public record GetStockNewsResult(bool StockFound, List<StockNewsDto> Data);
