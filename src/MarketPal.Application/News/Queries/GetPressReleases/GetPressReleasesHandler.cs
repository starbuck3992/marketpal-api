using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.News.Dtos;
using MediatR;

namespace MarketPal.Application.News.Queries.GetPressReleases;

public class GetPressReleasesHandler(
    IStockRepository stockRepository,
    IPressReleaseRepository pressReleaseRepository)
    : IRequestHandler<GetPressReleasesQuery, GetPressReleasesResult>
{
    public async Task<GetPressReleasesResult> Handle(GetPressReleasesQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetPressReleasesResult(false, []);

        var offset = request.Page * request.Limit;
        var articles = await pressReleaseRepository.GetByStockIdAsync(
            stock.Id, request.Limit, offset, ct);

        var dtos = articles.Select(a => new PressReleaseDto(
            Title: a.Title,
            Url: a.Url,
            PublishedDate: a.PublishedDate,
            Publisher: a.Publisher,
            Site: a.Site,
            Text: a.Text,
            Image: a.Image
        )).ToList();

        return new GetPressReleasesResult(true, dtos);
    }
}
