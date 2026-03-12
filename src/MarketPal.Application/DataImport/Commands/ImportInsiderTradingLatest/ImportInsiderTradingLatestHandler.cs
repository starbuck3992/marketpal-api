using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportInsiderTradingLatest;

public class ImportInsiderTradingLatestHandler : IRequestHandler<ImportInsiderTradingLatestCommand>
{
    private readonly IFmpClient _fmpClient;
    private readonly IStockRepository _stockRepository;
    private readonly IInsiderTradeRepository _insiderTradeRepository;

    public ImportInsiderTradingLatestHandler(
        IFmpClient fmpClient,
        IStockRepository stockRepository,
        IInsiderTradeRepository insiderTradeRepository)
    {
        _fmpClient = fmpClient;
        _stockRepository = stockRepository;
        _insiderTradeRepository = insiderTradeRepository;
    }

    public async Task Handle(ImportInsiderTradingLatestCommand request, CancellationToken ct)
    {
        var trades = await _fmpClient.GetInsiderTradingLatestAsync(request.Page, request.Limit, ct);

        if (trades.Count == 0)
            return;

        // Resolve symbols to StockIds
        var tickers = trades.Select(t => t.Symbol.ToUpper()).Distinct().ToList();
        var stocks = await _stockRepository.GetByTickersAsync(tickers, ct);
        var stockByTicker = stocks.ToDictionary(s => s.Ticker.ToUpper());

        // Filter to only trades whose stock exists in our DB
        var matched = trades
            .Where(t => stockByTicker.ContainsKey(t.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
            return;

        // Dedup by URL against existing DB rows
        var candidateUrls = matched.Select(t => t.Url).Distinct().ToList();
        var existingUrls = await _insiderTradeRepository.GetExistingUrlsAsync(candidateUrls, ct);

        var toInsert = new List<InsiderTrade>();
        var seenUrls = new HashSet<string>();

        foreach (var data in matched)
        {
            if (existingUrls.Contains(data.Url) || !seenUrls.Add(data.Url))
                continue;

            var stock = stockByTicker[data.Symbol.ToUpper()];
            toInsert.Add(new InsiderTrade
            {
                Id = Guid.NewGuid(),
                StockId = stock.Id,
                FilingDate = DateTime.SpecifyKind(data.FilingDate, DateTimeKind.Utc),
                TransactionDate = DateTime.SpecifyKind(data.TransactionDate, DateTimeKind.Utc),
                ReportingCik = data.ReportingCik,
                CompanyCik = data.CompanyCik,
                TransactionType = data.TransactionType,
                SecuritiesOwned = data.SecuritiesOwned,
                ReportingName = data.ReportingName,
                TypeOfOwner = data.TypeOfOwner,
                AcquisitionOrDisposition = data.AcquisitionOrDisposition,
                DirectOrIndirect = data.DirectOrIndirect,
                FormType = data.FormType,
                SecuritiesTransacted = data.SecuritiesTransacted,
                Price = data.Price,
                SecurityName = data.SecurityName,
                Url = data.Url,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }

        if (toInsert.Count == 0)
            return;

        _insiderTradeRepository.AddRange(toInsert);
        await _insiderTradeRepository.SaveChangesAsync(ct);
    }
}
