using System.Diagnostics;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.News;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportStockNews;

public class ImportStockNewsHandler : IRequestHandler<ImportStockNewsCommand>
{
    private readonly IFmpClient _fmpClient;
    private readonly IStockRepository _stockRepository;
    private readonly IStockNewsRepository _stockNewsRepository;
    private readonly ILogger<ImportStockNewsHandler> _logger;

    public ImportStockNewsHandler(
        IFmpClient fmpClient,
        IStockRepository stockRepository,
        IStockNewsRepository stockNewsRepository,
        ILogger<ImportStockNewsHandler> logger)
    {
        _fmpClient = fmpClient;
        _stockRepository = stockRepository;
        _stockNewsRepository = stockNewsRepository;
        _logger = logger;
    }

    public async Task Handle(ImportStockNewsCommand request, CancellationToken ct)
    {
        _logger.LogInformation("ImportStockNews started — page={Page}, limit={Limit}", request.Page, request.Limit);
        var sw = Stopwatch.StartNew();

        var articles = await _fmpClient.GetStockNewsAsync(request.Page, request.Limit, ct);

        if (articles.Count == 0)
        {
            _logger.LogWarning("ImportStockNews: no data returned from FMP");
            return;
        }

        var tickers = articles.Select(a => a.Symbol.ToUpper()).Distinct().ToList();
        var stocks = await _stockRepository.GetByTickersAsync(tickers, ct);
        var stockByTicker = stocks.ToDictionary(s => s.Ticker.ToUpper());

        var matched = articles
            .Where(a => stockByTicker.ContainsKey(a.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
        {
            _logger.LogWarning("ImportStockNews: no matching stocks found");
            return;
        }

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
        {
            sw.Stop();
            _logger.LogInformation("ImportStockNews: all {Matched} matched articles are duplicates, nothing to insert — completed in {ElapsedMs}ms",
                matched.Count, sw.ElapsedMilliseconds);
            return;
        }

        _stockNewsRepository.AddRange(toInsert);
        await _stockNewsRepository.SaveChangesAsync(ct);

        sw.Stop();
        _logger.LogInformation("ImportStockNews: fetched {Fetched}, matched {Matched}, duplicates {Duplicates}, inserted {Inserted} — completed in {ElapsedMs}ms",
            articles.Count, matched.Count, existingUrls.Count, toInsert.Count, sw.ElapsedMilliseconds);
    }
}
