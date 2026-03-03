using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using Microsoft.Extensions.Configuration;

namespace MarketPal.Infrastructure.ExternalApis.FinancialModelingPrep;

public class FmpClient : IFmpClient
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public FmpClient(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _apiKey = configuration["Fmp:ApiKey"] ?? throw new InvalidOperationException("Fmp ApiKey not configured");
    }

    public async Task<List<FmpCompanyProfileData>> GetBulkCompanyProfilesAsync(int part, CancellationToken ct = default)
    {
        var url = $"/stable/profile-bulk?part={part}&apikey={_apiKey}";
        var csvContent = await _httpClient.GetStringAsync(url, ct);

        if (string.IsNullOrWhiteSpace(csvContent))
            return [];

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            PrepareHeaderForMatch = args => args.Header.ToLower(),
            MissingFieldFound = null,
            HeaderValidated = null,
            BadDataFound = null
        };

        using var reader = new StringReader(csvContent);
        using var csv = new CsvReader(reader, config);

        var records = csv.GetRecords<FmpCompanyProfileResponseDto>().ToList();

        return records.Count == 0
            ? []
            : records.Select(Map).ToList();
    }

    private static FmpCompanyProfileData Map(FmpCompanyProfileResponseDto r) => new(
        Symbol: r.Symbol,
        CompanyName: r.CompanyName,
        Exchange: r.Exchange,
        ExchangeFullName: r.ExchangeFullName,
        Currency: r.Currency,
        Sector: r.Sector,
        Industry: r.Industry,
        Country: r.Country,
        Cik: NullIfEmpty(r.Cik),
        Isin: NullIfEmpty(r.Isin),
        Cusip: NullIfEmpty(r.Cusip),
        Image: NullIfEmpty(r.Image),
        IsEtf: r.IsEtf,
        IsAdr: r.IsAdr,
        IsFund: r.IsFund,
        IsActivelyTrading: r.IsActivelyTrading,
        Price: ParseDecimal(r.Price),
        Change: ParseDecimal(r.Change),
        ChangePercentage: ParseDecimal(r.ChangePercentage),
        MarketCap: ParseDecimal(r.MarketCap),
        Description: NullIfEmpty(r.Description),
        Ceo: NullIfEmpty(r.Ceo),
        Website: NullIfEmpty(r.Website),
        FullTimeEmployees: int.TryParse(r.FullTimeEmployees, out var emp) ? emp : null
    );

    private static decimal ParseDecimal(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return 0m;
        try
        {
            return decimal.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }

    }

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;
}

// Internal DTO — only used here, matches exact FMP JSON field names
internal class FmpCompanyProfileResponseDto
{
    public string Symbol { get; set; } = string.Empty;
    public string? Price { get; set; }
    public string? MarketCap { get; set; }
    public string? Change { get; set; }
    public string? ChangePercentage { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;
    public string? Cik { get; set; }
    public string? Isin { get; set; }
    public string? Cusip { get; set; }
    public string ExchangeFullName { get; set; } = string.Empty;
    public string Exchange { get; set; } = string.Empty;
    public string Industry { get; set; } = string.Empty;
    public string? Website { get; set; }
    public string? Description { get; set; }
    public string? Ceo { get; set; }
    public string Sector { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string? FullTimeEmployees { get; set; }
    public string? Image { get; set; }
    public bool IsEtf { get; set; }
    public bool IsAdr { get; set; }
    public bool IsFund { get; set; }
    public bool IsActivelyTrading { get; set; }
}