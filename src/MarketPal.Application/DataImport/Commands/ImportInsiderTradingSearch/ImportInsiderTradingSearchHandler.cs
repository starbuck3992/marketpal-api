using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportInsiderTradingSearch;

public class ImportInsiderTradingSearchHandler : IRequestHandler<ImportInsiderTradingSearchCommand>
{
    private readonly IFmpClient _fmpClient;
    private readonly IStockRepository _stockRepository;
    private readonly IInsiderTradeRepository _insiderTradeRepository;

    public ImportInsiderTradingSearchHandler(
        IFmpClient fmpClient,
        IStockRepository stockRepository,
        IInsiderTradeRepository insiderTradeRepository)
    {
        _fmpClient = fmpClient;
        _stockRepository = stockRepository;
        _insiderTradeRepository = insiderTradeRepository;
    }

    public async Task Handle(ImportInsiderTradingSearchCommand request, CancellationToken ct)
    {
        var stock = await _stockRepository.GetByTickerAsync(request.Symbol.ToUpper(), ct);

        if (stock is null)
            return;

        var trades = await _fmpClient.GetInsiderTradingSearchAsync(
            request.Symbol, request.Page, request.Limit, ct);

        if (trades.Count == 0)
            return;

        // Dedup by URL against existing DB rows
        var candidateUrls = trades.Select(t => t.Url).Distinct().ToList();
        var existingUrls = await _insiderTradeRepository.GetExistingUrlsAsync(candidateUrls, ct);

        var toInsert = new List<InsiderTrade>();
        var seenUrls = new HashSet<string>();

        foreach (var data in trades)
        {
            if (existingUrls.Contains(data.Url) || !seenUrls.Add(data.Url))
                continue;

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
