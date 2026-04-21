using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MarketPal.Application.Financials.Helpers;
using MarketPal.Domain.Financials;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetInsiderTrades;

public class GetInsiderTradesHandler(
    IStockRepository stockRepository,
    IInsiderTradeRepository insiderTradeRepository,
    IFmpClient fmpClient)
    : IRequestHandler<GetInsiderTradesQuery, GetInsiderTradesResult>
{
    private const int MinRecords = 20;

    public async Task<GetInsiderTradesResult> Handle(GetInsiderTradesQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetInsiderTradesResult(false, []);

        var count = await insiderTradeRepository.CountByStockIdAsync(stock.Id, ct);
        if (count < MinRecords)
            await ImportFromFmp(request.Ticker, stock.Id, ct);

        var from = DateTime.SpecifyKind(request.From, DateTimeKind.Utc);
        var to = DateTime.SpecifyKind(request.To, DateTimeKind.Utc);

        var trades = await insiderTradeRepository.GetByStockIdAsync(
            stock.Id, from, to, ct);

        var dtos = trades.Select(t => new InsiderTradeDto(
            FilingDate: t.FilingDate,
            TransactionDate: t.TransactionDate,
            ReportingCik: t.ReportingCik,
            CompanyCik: t.CompanyCik,
            TransactionType: t.TransactionType,
            SecuritiesOwned: t.SecuritiesOwned,
            ReportingName: t.ReportingName,
            TypeOfOwner: t.TypeOfOwner,
            AcquisitionOrDisposition: t.AcquisitionOrDisposition,
            DirectOrIndirect: t.DirectOrIndirect,
            FormType: t.FormType,
            SecuritiesTransacted: t.SecuritiesTransacted,
            Price: t.Price,
            SecurityName: t.SecurityName,
            Url: t.Url,
            TransactionValue: InsiderTradeClassifier.GetTransactionValue(t.SecuritiesTransacted, t.Price),
            PercentageOfHoldings: InsiderTradeClassifier.GetPercentageOfHoldings(
                t.SecuritiesTransacted, t.SecuritiesOwned, t.AcquisitionOrDisposition),
            TransactionCategory: InsiderTradeClassifier.GetCategory(t.TransactionType),
            SentimentDirection: InsiderTradeClassifier.GetSentiment(t.TransactionType),
            FormTypeBase: InsiderTradeClassifier.GetFormTypeBase(t.FormType)
        )).ToList();

        return new GetInsiderTradesResult(true, dtos);
    }

    private async Task ImportFromFmp(string ticker, Guid stockId, CancellationToken ct)
    {
        var allItems = new List<Common.Models.FmpClient.FmpInsiderTradeData>();
        for (var page = 0; page < 5; page++)
        {
            var pageItems = await fmpClient.GetInsiderTradingSearchAsync(ticker, page, limit: 100, ct);
            if (pageItems.Count == 0) break;
            allItems.AddRange(pageItems);
        }

        if (allItems.Count == 0) return;

        var urls = allItems.Select(i => i.Url).Distinct().ToList();
        var existingKeys = await insiderTradeRepository.GetExistingCompositeKeysAsync(stockId, urls, ct);

        var toInsert = allItems
            .DistinctBy(i => (i.Url, i.SecuritiesTransacted, DateTime.SpecifyKind(i.TransactionDate, DateTimeKind.Utc), i.SecurityName))
            .Where(i => !existingKeys.Contains((i.Url, i.SecuritiesTransacted, DateTime.SpecifyKind(i.TransactionDate, DateTimeKind.Utc), i.SecurityName)))
            .Select(i => new InsiderTrade
            {
                Id = Guid.NewGuid(),
                StockId = stockId,
                FilingDate = DateTime.SpecifyKind(i.FilingDate, DateTimeKind.Utc),
                TransactionDate = DateTime.SpecifyKind(i.TransactionDate, DateTimeKind.Utc),
                ReportingCik = i.ReportingCik,
                CompanyCik = i.CompanyCik,
                TransactionType = i.TransactionType,
                SecuritiesOwned = i.SecuritiesOwned,
                ReportingName = i.ReportingName,
                TypeOfOwner = i.TypeOfOwner,
                AcquisitionOrDisposition = i.AcquisitionOrDisposition,
                DirectOrIndirect = i.DirectOrIndirect,
                FormType = i.FormType,
                SecuritiesTransacted = i.SecuritiesTransacted,
                Price = i.Price,
                SecurityName = i.SecurityName,
                Url = i.Url,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }).ToList();

        if (toInsert.Count == 0) return;

        insiderTradeRepository.AddRange(toInsert);
        await insiderTradeRepository.SaveChangesAsync(ct);
    }
}
