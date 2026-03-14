using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.News;
using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportStockNews;

public class ImportStockNewsHandler : IRequestHandler<ImportStockNewsCommand>
{
    private readonly IFmpClient _fmpClient;
    private readonly IStockRepository _stockRepository;
    private readonly IStockNewsRepository _stockNewsRepository;

    public ImportStockNewsHandler(
        IFmpClient fmpClient,
        IStockRepository stockRepository,
        IStockNewsRepository stockNewsRepository)
    {
        _fmpClient = fmpClient;
        _stockRepository = stockRepository;
        _stockNewsRepository = stockNewsRepository;
    }

    public async Task Handle(ImportStockNewsCommand request, CancellationToken ct)
    {
        var articles = await _fmpClient.GetStockNewsAsync(request.Page, request.Limit, ct);

        if (articles.Count == 0)
            return;

        // Resolve symbols to StockIds
        var tickers = articles.Select(a => a.Symbol.ToUpper()).Distinct().ToList();
        var stocks = await _stockRepository.GetByTickersAsync(tickers, ct);
        var stockByTicker = stocks.ToDictionary(s => s.Ticker.ToUpper());

        // Filter to only articles whose stock exists in our DB
        var matched = articles
            .Where(a => stockByTicker.ContainsKey(a.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
            return;

        // Dedup by URL against existing DB rows
        var candidateUrls = matched.Select(a => a.Url).Distinct().ToList();
        var existingUrls = await _stockNewsRepository.GetExistingUrlsAsync(candidateUrls, ct);

        var toInsert = new List<StockNews>();
        var seenUrls = new HashSet<string>();

        foreach (var data in matched)
        {
            if (existingUrls.Contains(data.Url) || !seenUrls.Add(data.Url))
                continue;

            var stock = stockByTicker[data.Symbol.ToUpper()];
            toInsert.Add(new StockNews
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

        _stockNewsRepository.AddRange(toInsert);
        await _stockNewsRepository.SaveChangesAsync(ct);
    }
}
