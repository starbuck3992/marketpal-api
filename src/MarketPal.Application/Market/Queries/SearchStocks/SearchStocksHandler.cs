using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MediatR;

namespace MarketPal.Application.Market.Queries.SearchStocks;

public class SearchStocksHandler : IRequestHandler<SearchStocksQuery, List<StockSearchResultDto>>
{
    private readonly IStockRepository _stockRepository;
    
    public SearchStocksHandler(IStockRepository stockRepository)
    {
        _stockRepository = stockRepository;
    }
    
    public async Task<List<StockSearchResultDto>> Handle(SearchStocksQuery request, CancellationToken ct)
    {
        if (request.Query.Length < 2)
            return [];

        var stocks = await _stockRepository.SearchAsync(request.Query, ct);

        return stocks.Select(s => new StockSearchResultDto(
            Id: s.Id,
            Ticker: s.Ticker,
            Name: s.Name,
            LogoUrl: s.LogoUrl,
            Exchange: s.Exchange,
            Sector: s.Sector
        )).ToList();
    }
}