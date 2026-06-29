using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Domain.Auth;
using MediatR;

namespace MarketPal.Application.Market.Queries.GetStockByTicker;

public class GetStockByTickerHandler : IRequestHandler<GetStockByTickerQuery, StockDetailDto?>
{
    private readonly IStockRepository _stockRepository;
    private readonly ICompanyProfileRepository _companyProfileRepository;
    private readonly ITranslationService _translationService;
    private readonly IUserRepository _userRepository;

    public GetStockByTickerHandler(
        IStockRepository stockRepository,
        ICompanyProfileRepository companyProfileRepository,
        ITranslationService translationService,
        IUserRepository userRepository)
    {
        _stockRepository = stockRepository;
        _companyProfileRepository = companyProfileRepository;
        _translationService = translationService;
        _userRepository = userRepository;
    }

    public async Task<StockDetailDto?> Handle(GetStockByTickerQuery request, CancellationToken ct)
    {
        var stock = await _stockRepository.GetByTickerAsync(request.Ticker, ct);

        if (stock == null)
            return null;

        var language = await _userRepository.GetLanguageAsync(request.UserId, ct) ?? UserLanguages.Default;
        var description = await ResolveDescriptionAsync(stock.Profile, language, ct);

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
            Description: description,
            Ceo: stock.Profile?.Ceo,
            Website: stock.Profile?.Website,
            Employees: stock.Profile?.Employees
        );
    }

    /// <summary>
    /// Returns the company description in the user's language. English users get the canonical
    /// Description as-is. Czech users get DescriptionCs, lazily translating + persisting it on first
    /// request (shared across all users). Fails open: any translation error returns English.
    /// </summary>
    private async Task<string?> ResolveDescriptionAsync(
        Domain.Market.CompanyProfile? profile, string language, CancellationToken ct)
    {
        if (profile?.Description is null)
            return profile?.Description;

        if (language != UserLanguages.Czech)
            return profile.Description;

        if (!string.IsNullOrEmpty(profile.DescriptionCs))
            return profile.DescriptionCs;

        try
        {
            profile.DescriptionCs = await _translationService.TranslateToCzechAsync(profile.Description, ct);
            _companyProfileRepository.Update(profile);
            await _companyProfileRepository.SaveChangesAsync(ct);
            return profile.DescriptionCs;
        }
        catch
        {
            // Translation is best-effort — never fail the request over it; fall back to English.
            return profile.Description;
        }
    }
}
