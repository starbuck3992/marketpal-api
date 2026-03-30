using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetInsiderTrades;

public class GetInsiderTradesHandler(
    IStockRepository stockRepository,
    IInsiderTradeRepository insiderTradeRepository)
    : IRequestHandler<GetInsiderTradesQuery, GetInsiderTradesResult>
{
    public async Task<GetInsiderTradesResult> Handle(GetInsiderTradesQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetInsiderTradesResult(false, []);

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
            Url: t.Url
        )).ToList();

        return new GetInsiderTradesResult(true, dtos);
    }
}
