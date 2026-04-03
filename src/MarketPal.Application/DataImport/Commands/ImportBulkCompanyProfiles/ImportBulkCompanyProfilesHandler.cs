using System.Diagnostics;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Application.Common.Models.FmpClient;
using MarketPal.Domain.Market;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportBulkCompanyProfiles;

public class ImportBulkCompanyProfilesHandler : IRequestHandler<ImportBulkCompanyProfilesCommand>
{
    private readonly IFmpClient _fmpClient;
    private readonly IStockRepository _stockRepository;
    private readonly ILogger<ImportBulkCompanyProfilesHandler> _logger;

    public ImportBulkCompanyProfilesHandler(
        IFmpClient fmpClient,
        IStockRepository stockRepository,
        ILogger<ImportBulkCompanyProfilesHandler> logger)
    {
        _fmpClient = fmpClient;
        _stockRepository = stockRepository;
        _logger = logger;
    }

    public async Task Handle(ImportBulkCompanyProfilesCommand request, CancellationToken ct)
    {
        _logger.LogInformation("ImportBulkCompanyProfiles started");
        var sw = Stopwatch.StartNew();
        var part = 0;

        while (true)
        {
            var profiles = await _fmpClient.GetBulkCompanyProfilesAsync(part, ct);

            if (profiles.Count == 0)
                break;

            await UpsertProfilesAsync(profiles, part, ct);
            part++;
        }

        sw.Stop();
        _logger.LogInformation("ImportBulkCompanyProfiles completed in {ElapsedMs}ms — total parts: {Parts}", sw.ElapsedMilliseconds, part);
    }

    private async Task UpsertProfilesAsync(List<FmpCompanyProfileData> profiles, int part, CancellationToken ct)
    {
        var tickers = profiles.Select(p => p.Symbol.ToUpper()).ToList();

        var existingStocks = await _stockRepository.GetByTickersAsync(tickers, ct);
        var existingByTicker = existingStocks.ToDictionary(s => s.Ticker);

        var updated = 0;
        var inserted = 0;

        foreach (var data in profiles)
        {
            if (existingByTicker.TryGetValue(data.Symbol.ToUpper(), out var existing))
            {
                UpdateStock(existing, data);
                _stockRepository.UpdateRange([existing]);
                updated++;
            }
            else
            {
                var stock = CreateStock(data);
                _stockRepository.Add(stock);
                inserted++;
            }
        }

        await _stockRepository.SaveChangesAsync(ct);

        _logger.LogInformation("Part {Part}: fetched {Fetched}, updated {Updated}, inserted {Inserted}",
            part, profiles.Count, updated, inserted);
    }

    private static Stock CreateStock(FmpCompanyProfileData data) => new()
    {
        Id = Guid.NewGuid(),
        Ticker = data.Symbol,
        Name = data.CompanyName,
        Exchange = data.Exchange,
        ExchangeFullName = data.ExchangeFullName,
        Currency = data.Currency,
        Sector = data.Sector,
        Industry = data.Industry,
        Country = data.Country,
        Cik = data.Cik,
        Isin = data.Isin,
        Cusip = data.Cusip,
        LogoUrl = data.Image,
        IsEtf = data.IsEtf,
        IsAdr = data.IsAdr,
        IsFund = data.IsFund,
        IsActive = data.IsActivelyTrading,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow,
        Quote = new StockQuote
        {
            Id = Guid.NewGuid(),
            Price = data.Price,
            Change = data.Change,
            ChangePct = data.ChangePercentage,
            MarketCap = data.MarketCap,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        },
        Profile = new CompanyProfile
        {
            Id = Guid.NewGuid(),
            Description = data.Description,
            Ceo = data.Ceo,
            Website = data.Website,
            Employees = data.FullTimeEmployees,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        }
    };

    private static void UpdateStock(Stock stock, FmpCompanyProfileData data)
    {
        stock.Name = data.CompanyName;
        stock.Exchange = data.Exchange;
        stock.ExchangeFullName = data.ExchangeFullName;
        stock.Currency = data.Currency;
        stock.Sector = data.Sector;
        stock.Industry = data.Industry;
        stock.Country = data.Country;
        stock.Cik = data.Cik;
        stock.Isin = data.Isin;
        stock.Cusip = data.Cusip;
        stock.LogoUrl = data.Image;
        stock.IsEtf = data.IsEtf;
        stock.IsAdr = data.IsAdr;
        stock.IsFund = data.IsFund;
        stock.IsActive = data.IsActivelyTrading;
        stock.UpdatedAt = DateTime.UtcNow;

        if (stock.Quote is not null)
        {
            stock.Quote.Price = data.Price;
            stock.Quote.Change = data.Change;
            stock.Quote.ChangePct = data.ChangePercentage;
            stock.Quote.MarketCap = data.MarketCap;
            stock.Quote.UpdatedAt = DateTime.UtcNow;
        }

        if (stock.Profile is not null)
        {
            stock.Profile.Description = data.Description;
            stock.Profile.Ceo = data.Ceo;
            stock.Profile.Website = data.Website;
            stock.Profile.Employees = data.FullTimeEmployees;
            stock.Profile.UpdatedAt = DateTime.UtcNow;
        }
    }
}