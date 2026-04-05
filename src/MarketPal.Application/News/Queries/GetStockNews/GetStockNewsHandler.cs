using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.News.Dtos;
using MarketPal.Domain.News;
using MediatR;

namespace MarketPal.Application.News.Queries.GetStockNews;

public class GetStockNewsHandler(
    IStockRepository stockRepository,
    IStockNewsRepository stockNewsRepository,
    IFmpClient fmpClient)
    : IRequestHandler<GetStockNewsQuery, GetStockNewsResult>
{
    private const int MinRecords = 5;

    public async Task<GetStockNewsResult> Handle(GetStockNewsQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetStockNewsResult(false, []);

        var count = await stockNewsRepository.CountByStockIdAsync(stock.Id, ct);
        if (count < MinRecords)
            await ImportFromFmp(request.Ticker, stock.Id, ct);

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

    private async Task ImportFromFmp(string ticker, Guid stockId, CancellationToken ct)
    {
        var from = DateTime.UtcNow.AddMonths(-12).ToString("yyyy-MM-dd");
        var to = DateTime.UtcNow.ToString("yyyy-MM-dd");

        var items = await fmpClient.GetStockNewsByTickerAsync(ticker, page: 0, limit: 20, from, to, ct);
        if (items.Count == 0) return;

        var urls = items.Select(i => i.Url).ToList();
        var existingUrls = await stockNewsRepository.GetExistingUrlsAsync(urls, ct);

        var toInsert = items
            .DistinctBy(i => i.Url)
            .Where(i => !existingUrls.Contains(i.Url))
            .Select(i => new StockNews
            {
                Id = Guid.NewGuid(),
                StockId = stockId,
                Title = i.Title,
                Url = i.Url,
                PublishedDate = DateTime.SpecifyKind(i.PublishedDate, DateTimeKind.Utc),
                Publisher = i.Publisher,
                Site = i.Site,
                Text = i.Text,
                Image = i.Image,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }).ToList();

        if (toInsert.Count == 0) return;

        stockNewsRepository.AddRange(toInsert);
        await stockNewsRepository.SaveChangesAsync(ct);
    }
}
