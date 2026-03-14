using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.News.Dtos;
using MediatR;

namespace MarketPal.Application.News.Queries.GetStockNews;

public class GetStockNewsHandler(
    IStockRepository stockRepository,
    IStockNewsRepository stockNewsRepository)
    : IRequestHandler<GetStockNewsQuery, GetStockNewsResult>
{
    public async Task<GetStockNewsResult> Handle(GetStockNewsQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetStockNewsResult(false, []);

        var offset = request.Page * request.Limit;
        var articles = await stockNewsRepository.GetByStockIdAsync(
            stock.Id, request.Limit, offset, ct);

        var dtos = articles.Select(a => new StockNewsDto(
            Title: a.Title,
            Url: a.Url,
            PublishedDate: a.PublishedDate,
            Publisher: a.Publisher,
            Site: a.Site,
            Text: a.Text,
            Image: a.Image
        )).ToList();

        return new GetStockNewsResult(true, dtos);
    }
}
