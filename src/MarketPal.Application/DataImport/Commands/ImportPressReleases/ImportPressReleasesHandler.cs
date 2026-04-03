using System.Diagnostics;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.News;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportPressReleases;

public class ImportPressReleasesHandler : IRequestHandler<ImportPressReleasesCommand>
{
    private readonly IFmpClient _fmpClient;
    private readonly IStockRepository _stockRepository;
    private readonly IPressReleaseRepository _pressReleaseRepository;
    private readonly ILogger<ImportPressReleasesHandler> _logger;

    public ImportPressReleasesHandler(
        IFmpClient fmpClient,
        IStockRepository stockRepository,
        IPressReleaseRepository pressReleaseRepository,
        ILogger<ImportPressReleasesHandler> logger)
    {
        _fmpClient = fmpClient;
        _stockRepository = stockRepository;
        _pressReleaseRepository = pressReleaseRepository;
        _logger = logger;
    }

    public async Task Handle(ImportPressReleasesCommand request, CancellationToken ct)
    {
        _logger.LogInformation("ImportPressReleases started — page={Page}, limit={Limit}", request.Page, request.Limit);
        var sw = Stopwatch.StartNew();

        var articles = await _fmpClient.GetPressReleasesAsync(request.Page, request.Limit, ct);

        if (articles.Count == 0)
        {
            _logger.LogWarning("ImportPressReleases: no data returned from FMP");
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
            _logger.LogWarning("ImportPressReleases: no matching stocks found");
            return;
        }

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
        {
            sw.Stop();
            _logger.LogInformation("ImportPressReleases: all {Matched} matched articles are duplicates, nothing to insert — completed in {ElapsedMs}ms",
                matched.Count, sw.ElapsedMilliseconds);
            return;
        }

        _pressReleaseRepository.AddRange(toInsert);
        await _pressReleaseRepository.SaveChangesAsync(ct);

        sw.Stop();
        _logger.LogInformation("ImportPressReleases: fetched {Fetched}, matched {Matched}, duplicates {Duplicates}, inserted {Inserted} — completed in {ElapsedMs}ms",
            articles.Count, matched.Count, existingUrls.Count, toInsert.Count, sw.ElapsedMilliseconds);
    }
}
