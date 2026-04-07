using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MediatR;

namespace MarketPal.Application.Market.Queries.GetStockByTicker;

public class GetStockByTickerHandler : IRequestHandler<GetStockByTickerQuery, StockDetailDto?>
{
    private readonly IStockRepository _stockRepository;
    private readonly ICompanyProfileRepository _companyProfileRepository;
    private readonly ITranslationService _translationService;

    public GetStockByTickerHandler(
        IStockRepository stockRepository,
        ICompanyProfileRepository companyProfileRepository,
        ITranslationService translationService)
    {
        _stockRepository = stockRepository;
        _companyProfileRepository = companyProfileRepository;
        _translationService = translationService;
    }

    public async Task<StockDetailDto?> Handle(GetStockByTickerQuery request, CancellationToken ct)
    {
        var stock = await _stockRepository.GetByTickerAsync(request.Ticker, ct);

        if (stock == null)
            return null;

        stock.LastRetrieval = DateTime.UtcNow;
        _stockRepository.Update(stock);
        await _stockRepository.SaveChangesAsync(ct);

        if (stock.Profile is { Description: not null, DescriptionCs: null })
        {
            stock.Profile.DescriptionCs = await _translationService.TranslateToCzechAsync(
                stock.Profile.Description, ct);
            _companyProfileRepository.Update(stock.Profile);
            await _companyProfileRepository.SaveChangesAsync(ct);
        }

        return new StockDetailDto(
            Id: stock.Id,
            Ticker: stock.Ticker,
            Name: stock.Name,
            Exchange: stock.Exchange,
            ExchangeFullName: stock.ExchangeFullName,
            Currency: stock.Currency,
            Sector: stock.Sector,
            Industry: stock.Industry,
            Country: stock.Country,
            Cik: stock.Cik,
            Isin: stock.Isin,
            Cusip: stock.Cusip,
            LogoUrl: stock.LogoUrl,
            IsEtf: stock.IsEtf,
            IsAdr: stock.IsAdr,
            IsFund: stock.IsFund,
            IsActive: stock.IsActive,
            Price: stock.Quote?.Price,
            Change: stock.Quote?.Change,
            ChangePct: stock.Quote?.ChangePct,
            MarketCap: stock.Quote?.MarketCap,
            Description: stock.Profile?.Description,
            DescriptionCs: stock.Profile?.DescriptionCs,
            Ceo: stock.Profile?.Ceo,
            Website: stock.Profile?.Website,
            Employees: stock.Profile?.Employees
        );
    }
}
