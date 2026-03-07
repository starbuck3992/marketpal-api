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
    
    public async Task<List<FmpIncomeStatementData>> GetBulkIncomeStatementsAsync(int year, string period, CancellationToken ct = default)
    {
        var url = $"/stable/income-statement-bulk?year={year}&period={period}&apikey={_apiKey}";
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

        var records = csv.GetRecords<FmpIncomeStatementResponseDto>().ToList();

        return records.Count == 0
            ? []
            : records.Select(MapIncomeStatement).ToList();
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
    
    private static FmpIncomeStatementData MapIncomeStatement(FmpIncomeStatementResponseDto r) => new(
    Symbol: r.Symbol,
    Date: DateOnly.Parse(r.Date, CultureInfo.InvariantCulture),
    ReportedCurrency: r.ReportedCurrency ?? "USD",
    Cik: NullIfEmpty(r.Cik),
    FilingDate: DateOnly.TryParse(r.FilingDate, CultureInfo.InvariantCulture, out var fd) ? fd : default,
    AcceptedDate: DateTime.TryParse(r.AcceptedDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var ad) ? ad : default,
    FiscalYear: int.TryParse(r.FiscalYear, out var fy) ? fy : 0,
    Period: r.Period ?? "FY",
    Revenue: ParseDecimal(r.Revenue),
    CostOfRevenue: ParseDecimal(r.CostOfRevenue),
    GrossProfit: ParseDecimal(r.GrossProfit),
    ResearchAndDevelopmentExpenses: ParseDecimal(r.ResearchAndDevelopmentExpenses),
    GeneralAndAdministrativeExpenses: ParseDecimal(r.GeneralAndAdministrativeExpenses),
    SellingAndMarketingExpenses: ParseDecimal(r.SellingAndMarketingExpenses),
    SellingGeneralAndAdministrativeExpenses: ParseDecimal(r.SellingGeneralAndAdministrativeExpenses),
    OtherExpenses: ParseDecimal(r.OtherExpenses),
    OperatingExpenses: ParseDecimal(r.OperatingExpenses),
    CostAndExpenses: ParseDecimal(r.CostAndExpenses),
    NetInterestIncome: ParseDecimal(r.NetInterestIncome),
    InterestIncome: ParseDecimal(r.InterestIncome),
    InterestExpense: ParseDecimal(r.InterestExpense),
    DepreciationAndAmortization: ParseDecimal(r.DepreciationAndAmortization),
    Ebitda: ParseDecimal(r.Ebitda),
    Ebit: ParseDecimal(r.Ebit),
    NonOperatingIncomeExcludingInterest: ParseDecimal(r.NonOperatingIncomeExcludingInterest),
    OperatingIncome: ParseDecimal(r.OperatingIncome),
    TotalOtherIncomeExpensesNet: ParseDecimal(r.TotalOtherIncomeExpensesNet),
    IncomeBeforeTax: ParseDecimal(r.IncomeBeforeTax),
    IncomeTaxExpense: ParseDecimal(r.IncomeTaxExpense),
    NetIncomeFromContinuingOperations: ParseDecimal(r.NetIncomeFromContinuingOperations),
    NetIncomeFromDiscontinuedOperations: ParseDecimal(r.NetIncomeFromDiscontinuedOperations),
    OtherAdjustmentsToNetIncome: ParseDecimal(r.OtherAdjustmentsToNetIncome),
    NetIncome: ParseDecimal(r.NetIncome),
    NetIncomeDeductions: ParseDecimal(r.NetIncomeDeductions),
    BottomLineNetIncome: ParseDecimal(r.BottomLineNetIncome),
    Eps: ParseDecimal(r.Eps),
    EpsDiluted: ParseDecimal(r.EpsDiluted),
    WeightedAverageShsOut: ParseDecimal(r.WeightedAverageShsOut),
    WeightedAverageShsOutDil: ParseDecimal(r.WeightedAverageShsOutDil)
);

    private static decimal ParseDecimal(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.ToLower() == "infinity") return 0m;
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

internal class FmpIncomeStatementResponseDto
{
    public string Date { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public string? ReportedCurrency { get; set; }
    public string? Cik { get; set; }
    public string? FilingDate { get; set; }
    public string? AcceptedDate { get; set; }
    public string? FiscalYear { get; set; }
    public string? Period { get; set; }
    public string? Revenue { get; set; }
    public string? CostOfRevenue { get; set; }
    public string? GrossProfit { get; set; }
    public string? ResearchAndDevelopmentExpenses { get; set; }
    public string? GeneralAndAdministrativeExpenses { get; set; }
    public string? SellingAndMarketingExpenses { get; set; }
    public string? SellingGeneralAndAdministrativeExpenses { get; set; }
    public string? OtherExpenses { get; set; }
    public string? OperatingExpenses { get; set; }
    public string? CostAndExpenses { get; set; }
    public string? NetInterestIncome { get; set; }
    public string? InterestIncome { get; set; }
    public string? InterestExpense { get; set; }
    public string? DepreciationAndAmortization { get; set; }
    public string? Ebitda { get; set; }
    public string? Ebit { get; set; }
    public string? NonOperatingIncomeExcludingInterest { get; set; }
    public string? OperatingIncome { get; set; }
    public string? TotalOtherIncomeExpensesNet { get; set; }
    public string? IncomeBeforeTax { get; set; }
    public string? IncomeTaxExpense { get; set; }
    public string? NetIncomeFromContinuingOperations { get; set; }
    public string? NetIncomeFromDiscontinuedOperations { get; set; }
    public string? OtherAdjustmentsToNetIncome { get; set; }
    public string? NetIncome { get; set; }
    public string? NetIncomeDeductions { get; set; }
    public string? BottomLineNetIncome { get; set; }
    public string? Eps { get; set; }
    public string? EpsDiluted { get; set; }
    public string? WeightedAverageShsOut { get; set; }
    public string? WeightedAverageShsOutDil { get; set; }
}