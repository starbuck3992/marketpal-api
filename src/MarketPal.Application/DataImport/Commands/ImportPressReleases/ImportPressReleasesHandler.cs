using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.News;
using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportPressReleases;

public class ImportPressReleasesHandler : IRequestHandler<ImportPressReleasesCommand>
{
    private readonly IFmpClient _fmpClient;
    private readonly IStockRepository _stockRepository;
    private readonly IPressReleaseRepository _pressReleaseRepository;

    public ImportPressReleasesHandler(
        IFmpClient fmpClient,
        IStockRepository stockRepository,
        IPressReleaseRepository pressReleaseRepository)
    {
        _fmpClient = fmpClient;
        _stockRepository = stockRepository;
        _pressReleaseRepository = pressReleaseRepository;
    }

    public async Task Handle(ImportPressReleasesCommand request, CancellationToken ct)
    {
        var articles = await _fmpClient.GetPressReleasesAsync(request.Page, request.Limit, ct);

        if (articles.Count == 0)
            return;

        var tickers = articles.Select(a => a.Symbol.ToUpper()).Distinct().ToList();
        var stocks = await _stockRepository.GetByTickersAsync(tickers, ct);
        var stockByTicker = stocks.ToDictionary(s => s.Ticker.ToUpper());

        var matched = articles
            .Where(a => stockByTicker.ContainsKey(a.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
            return;

        var candidateUrls = matched.Select(a => a.Url).Distinct().ToList();
        var existingUrls = await _pressReleaseRepository.GetExistingUrlsAsync(candidateUrls, ct);

        var toInsert = new List<PressRelease>();
        var seenUrls = new HashSet<string>();

        foreach (var data in matched)
        {
            if (existingUrls.Contains(data.Url) || !seenUrls.Add(data.Url))
                continue;

            var stock = stockByTicker[data.Symbol.ToUpper()];
            toInsert.Add(new PressRelease
            {
                Id = Guid.NewGuid(),
                StockId = stock.Id,
                Title = data.Title,
                Url = data.Url,
                PublishedDate = DateTime.SpecifyKind(data.PublishedDate, DateTimeKind.Utc),
                Publisher = data.Publisher,
                Site = data.Site,
                Text = data.Text,
                Image = data.Image,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }

        if (toInsert.Count == 0)
            return;

        _pressReleaseRepository.AddRange(toInsert);
        await _pressReleaseRepository.SaveChangesAsync(ct);
    }
}
