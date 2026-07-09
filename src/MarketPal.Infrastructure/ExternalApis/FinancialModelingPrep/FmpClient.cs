using System.Globalization;
using System.Net.Http.Json;
using CsvHelper;
using CsvHelper.Configuration;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Application.Common.Models.FmpClient;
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

        try
        {
            using var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode) return [];

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var reader = new StreamReader(stream);
            using var csv = new CsvReader(reader, CreateCsvConfig());

            var records = csv.GetRecords<FmpCompanyProfileResponseDto>().ToList();

            return records.Count == 0
                ? []
                : records.Select(Map).ToList();
        }
        catch
        {
            return [];
        }
    }
    
    public async Task<List<FmpStockQuoteData>> GetBulkStockQuotesAsync(int part, CancellationToken ct = default)
    {
        var url = $"/stable/profile-bulk?part={part}&apikey={_apiKey}";

        try
        {
            using var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode) return [];

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var reader = new StreamReader(stream);
            using var csv = new CsvReader(reader, CreateCsvConfig());

            var records = csv.GetRecords<FmpStockQuoteResponseDto>().ToList();

            return records.Count == 0
                ? []
                : records.Select(r =>
                {
                    var (yearLow, yearHigh) = ParseRange(r.Range);
                    return new FmpStockQuoteData(
                        Symbol: r.Symbol,
                        Price: ParseDecimal(r.Price, 18, 4),
                        Change: ParseDecimal(r.Change, 18, 4),
                        ChangePct: ParseDecimal(r.ChangePercentage, 8, 4),
                        MarketCap: ParseDecimal(r.MarketCap),
                        YearLow: yearLow,
                        YearHigh: yearHigh
                    );
                }).ToList();
        }
        catch
        {
            return [];
        }
    }

    // The profile-bulk CSV carries the 52-week range as a single "low-high" string
    // (e.g. "169.21-277.32"). Prices are never negative, so splitting on '-' is safe.
    private static (decimal? Low, decimal? High) ParseRange(string? range)
    {
        if (string.IsNullOrWhiteSpace(range)) return (null, null);

        var parts = range.Split('-', 2, StringSplitOptions.TrimEntries);
        if (parts.Length != 2) return (null, null);

        decimal? low = decimal.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var l) ? Clamp(l, 18, 4) : null;
        decimal? high = decimal.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var h) ? Clamp(h, 18, 4) : null;
        return (low, high);
    }

    public async Task<List<FmpIncomeStatementData>> GetBulkIncomeStatementsAsync(int year, string period, CancellationToken ct = default)
    {
        var url = $"/stable/income-statement-bulk?year={year}&period={period}&apikey={_apiKey}";

        using var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode) return [];

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, CreateCsvConfig());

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
        Price: ParseDecimal(r.Price, 18, 4),
        Change: ParseDecimal(r.Change, 18, 4),
        ChangePercentage: ParseDecimal(r.ChangePercentage, 8, 4), // Yes 8, 4 is correct :)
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
    Eps: ParseDecimal(r.Eps, 18, 6),
    EpsDiluted: ParseDecimal(r.EpsDiluted, 18, 6),
    WeightedAverageShsOut: ParseDecimal(r.WeightedAverageShsOut, 24, 0),
    WeightedAverageShsOutDil: ParseDecimal(r.WeightedAverageShsOutDil, 24, 0)
);

    public async Task<List<FmpBalanceSheetData>> GetBulkBalanceSheetsAsync(int year, string period, CancellationToken ct = default)
    {
        var url = $"/stable/balance-sheet-statement-bulk?year={year}&period={period}&apikey={_apiKey}";

        using var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode) return [];

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, CreateCsvConfig());

        var records = csv.GetRecords<FmpBalanceSheetResponseDto>().ToList();

        return records.Count == 0
            ? []
            : records.Select(MapBalanceSheet).ToList();
    }

    public async Task<List<FmpCashFlowStatementData>> GetBulkCashFlowStatementsAsync(int year, string period, CancellationToken ct = default)
    {
        var url = $"/stable/cash-flow-statement-bulk?year={year}&period={period}&apikey={_apiKey}";

        using var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode) return [];

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, CreateCsvConfig());

        var records = csv.GetRecords<FmpCashFlowStatementResponseDto>().ToList();

        return records.Count == 0
            ? []
            : records.Select(MapCashFlowStatement).ToList();
    }

    private static FmpBalanceSheetData MapBalanceSheet(FmpBalanceSheetResponseDto r) => new(
        Symbol: r.Symbol,
        Date: DateOnly.Parse(r.Date, CultureInfo.InvariantCulture),
        ReportedCurrency: r.ReportedCurrency ?? "USD",
        Cik: NullIfEmpty(r.Cik),
        FilingDate: DateOnly.TryParse(r.FilingDate, CultureInfo.InvariantCulture, out var fd) ? fd : default,
        AcceptedDate: DateTime.TryParse(r.AcceptedDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var ad) ? ad : default,
        FiscalYear: int.TryParse(r.FiscalYear, out var fy) ? fy : 0,
        Period: r.Period ?? "FY",
        CashAndCashEquivalents: ParseDecimal(r.CashAndCashEquivalents),
        ShortTermInvestments: ParseDecimal(r.ShortTermInvestments),
        CashAndShortTermInvestments: ParseDecimal(r.CashAndShortTermInvestments),
        NetReceivables: ParseDecimal(r.NetReceivables),
        AccountsReceivables: ParseDecimal(r.AccountsReceivables),
        OtherReceivables: ParseDecimal(r.OtherReceivables),
        Inventory: ParseDecimal(r.Inventory),
        Prepaids: ParseDecimal(r.Prepaids),
        OtherCurrentAssets: ParseDecimal(r.OtherCurrentAssets),
        TotalCurrentAssets: ParseDecimal(r.TotalCurrentAssets),
        PropertyPlantEquipmentNet: ParseDecimal(r.PropertyPlantEquipmentNet),
        Goodwill: ParseDecimal(r.Goodwill),
        IntangibleAssets: ParseDecimal(r.IntangibleAssets),
        GoodwillAndIntangibleAssets: ParseDecimal(r.GoodwillAndIntangibleAssets),
        LongTermInvestments: ParseDecimal(r.LongTermInvestments),
        TaxAssets: ParseDecimal(r.TaxAssets),
        OtherNonCurrentAssets: ParseDecimal(r.OtherNonCurrentAssets),
        TotalNonCurrentAssets: ParseDecimal(r.TotalNonCurrentAssets),
        OtherAssets: ParseDecimal(r.OtherAssets),
        TotalAssets: ParseDecimal(r.TotalAssets),
        TotalPayables: ParseDecimal(r.TotalPayables),
        AccountPayables: ParseDecimal(r.AccountPayables),
        OtherPayables: ParseDecimal(r.OtherPayables),
        AccruedExpenses: ParseDecimal(r.AccruedExpenses),
        ShortTermDebt: ParseDecimal(r.ShortTermDebt),
        CapitalLeaseObligationsCurrent: ParseDecimal(r.CapitalLeaseObligationsCurrent),
        TaxPayables: ParseDecimal(r.TaxPayables),
        DeferredRevenue: ParseDecimal(r.DeferredRevenue),
        OtherCurrentLiabilities: ParseDecimal(r.OtherCurrentLiabilities),
        TotalCurrentLiabilities: ParseDecimal(r.TotalCurrentLiabilities),
        LongTermDebt: ParseDecimal(r.LongTermDebt),
        CapitalLeaseObligationsNonCurrent: ParseDecimal(r.CapitalLeaseObligationsNonCurrent),
        DeferredRevenueNonCurrent: ParseDecimal(r.DeferredRevenueNonCurrent),
        DeferredTaxLiabilitiesNonCurrent: ParseDecimal(r.DeferredTaxLiabilitiesNonCurrent),
        OtherNonCurrentLiabilities: ParseDecimal(r.OtherNonCurrentLiabilities),
        TotalNonCurrentLiabilities: ParseDecimal(r.TotalNonCurrentLiabilities),
        OtherLiabilities: ParseDecimal(r.OtherLiabilities),
        CapitalLeaseObligations: ParseDecimal(r.CapitalLeaseObligations),
        TotalLiabilities: ParseDecimal(r.TotalLiabilities),
        TreasuryStock: ParseDecimal(r.TreasuryStock),
        PreferredStock: ParseDecimal(r.PreferredStock),
        CommonStock: ParseDecimal(r.CommonStock),
        RetainedEarnings: ParseDecimal(r.RetainedEarnings),
        AdditionalPaidInCapital: ParseDecimal(r.AdditionalPaidInCapital),
        AccumulatedOtherComprehensiveIncomeLoss: ParseDecimal(r.AccumulatedOtherComprehensiveIncomeLoss),
        OtherTotalStockholdersEquity: ParseDecimal(r.OtherTotalStockholdersEquity),
        TotalStockholdersEquity: ParseDecimal(r.TotalStockholdersEquity),
        TotalEquity: ParseDecimal(r.TotalEquity),
        MinorityInterest: ParseDecimal(r.MinorityInterest),
        TotalLiabilitiesAndTotalEquity: ParseDecimal(r.TotalLiabilitiesAndTotalEquity),
        TotalInvestments: ParseDecimal(r.TotalInvestments),
        TotalDebt: ParseDecimal(r.TotalDebt),
        NetDebt: ParseDecimal(r.NetDebt)
    );

    private static FmpCashFlowStatementData MapCashFlowStatement(FmpCashFlowStatementResponseDto r) => new(
        Symbol: r.Symbol,
        Date: DateOnly.Parse(r.Date, CultureInfo.InvariantCulture),
        ReportedCurrency: r.ReportedCurrency ?? "USD",
        Cik: NullIfEmpty(r.Cik),
        FilingDate: DateOnly.TryParse(r.FilingDate, CultureInfo.InvariantCulture, out var fd) ? fd : default,
        AcceptedDate: DateTime.TryParse(r.AcceptedDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var ad) ? ad : default,
        FiscalYear: int.TryParse(r.FiscalYear, out var fy) ? fy : 0,
        Period: r.Period ?? "FY",
        NetIncome: ParseDecimal(r.NetIncome),
        DepreciationAndAmortization: ParseDecimal(r.DepreciationAndAmortization),
        DeferredIncomeTax: ParseDecimal(r.DeferredIncomeTax),
        StockBasedCompensation: ParseDecimal(r.StockBasedCompensation),
        ChangeInWorkingCapital: ParseDecimal(r.ChangeInWorkingCapital),
        AccountsReceivables: ParseDecimal(r.AccountsReceivables),
        Inventory: ParseDecimal(r.Inventory),
        AccountsPayables: ParseDecimal(r.AccountsPayables),
        OtherWorkingCapital: ParseDecimal(r.OtherWorkingCapital),
        OtherNonCashItems: ParseDecimal(r.OtherNonCashItems),
        NetCashProvidedByOperatingActivities: ParseDecimal(r.NetCashProvidedByOperatingActivities),
        InvestmentsInPropertyPlantAndEquipment: ParseDecimal(r.InvestmentsInPropertyPlantAndEquipment),
        AcquisitionsNet: ParseDecimal(r.AcquisitionsNet),
        PurchasesOfInvestments: ParseDecimal(r.PurchasesOfInvestments),
        SalesMaturitiesOfInvestments: ParseDecimal(r.SalesMaturitiesOfInvestments),
        OtherInvestingActivities: ParseDecimal(r.OtherInvestingActivities),
        NetCashProvidedByInvestingActivities: ParseDecimal(r.NetCashProvidedByInvestingActivities),
        NetDebtIssuance: ParseDecimal(r.NetDebtIssuance),
        LongTermNetDebtIssuance: ParseDecimal(r.LongTermNetDebtIssuance),
        ShortTermNetDebtIssuance: ParseDecimal(r.ShortTermNetDebtIssuance),
        NetStockIssuance: ParseDecimal(r.NetStockIssuance),
        NetCommonStockIssuance: ParseDecimal(r.NetCommonStockIssuance),
        CommonStockIssuance: ParseDecimal(r.CommonStockIssuance),
        CommonStockRepurchased: ParseDecimal(r.CommonStockRepurchased),
        NetPreferredStockIssuance: ParseDecimal(r.NetPreferredStockIssuance),
        NetDividendsPaid: ParseDecimal(r.NetDividendsPaid),
        CommonDividendsPaid: ParseDecimal(r.CommonDividendsPaid),
        PreferredDividendsPaid: ParseDecimal(r.PreferredDividendsPaid),
        OtherFinancingActivities: ParseDecimal(r.OtherFinancingActivities),
        NetCashProvidedByFinancingActivities: ParseDecimal(r.NetCashProvidedByFinancingActivities),
        EffectOfForexChangesOnCash: ParseDecimal(r.EffectOfForexChangesOnCash),
        NetChangeInCash: ParseDecimal(r.NetChangeInCash),
        CashAtEndOfPeriod: ParseDecimal(r.CashAtEndOfPeriod),
        CashAtBeginningOfPeriod: ParseDecimal(r.CashAtBeginningOfPeriod),
        OperatingCashFlow: ParseDecimal(r.OperatingCashFlow),
        CapitalExpenditure: ParseDecimal(r.CapitalExpenditure),
        FreeCashFlow: ParseDecimal(r.FreeCashFlow),
        IncomeTaxesPaid: ParseDecimal(r.IncomeTaxesPaid),
        InterestPaid: ParseDecimal(r.InterestPaid)
    );

    public async Task<List<FmpRevenueProductSegmentationData>> GetRevenueProductSegmentationAsync(
        string symbol, string period = "annual", CancellationToken ct = default)
    {
        var url = $"/stable/revenue-product-segmentation?symbol={symbol}&period={period}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpRevenueSegmentationResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items.Select(item => new FmpRevenueProductSegmentationData(
                Symbol: item.Symbol,
                FiscalYear: item.FiscalYear,
                Period: item.Period,
                ReportedCurrency: item.ReportedCurrency,
                Date: DateOnly.Parse(item.Date),
                Data: item.Data?.ToDictionary(
                    kv => kv.Key,
                    kv => ClampToPrecision(kv.Value, 24, 2)) ?? new Dictionary<string, decimal>()
            )).ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<FmpRevenueGeographicSegmentationData>> GetRevenueGeographicSegmentationAsync(
        string symbol, string period = "annual", CancellationToken ct = default)
    {
        var url = $"/stable/revenue-geographic-segmentation?symbol={symbol}&period={period}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpRevenueSegmentationResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items.Select(item => new FmpRevenueGeographicSegmentationData(
                Symbol: item.Symbol,
                FiscalYear: item.FiscalYear,
                Period: item.Period,
                ReportedCurrency: item.ReportedCurrency,
                Date: DateOnly.Parse(item.Date),
                Data: item.Data?.ToDictionary(
                    kv => kv.Key,
                    kv => ClampToPrecision(kv.Value, 24, 2)) ?? new Dictionary<string, decimal>()
            )).ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<FmpStockNewsData>> GetStockNewsAsync(
        int page = 0, int limit = 100, CancellationToken ct = default)
    {
        var url = $"/stable/news/stock-latest?page={page}&limit={limit}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpStockNewsResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items.Select(r => new FmpStockNewsData(
                Symbol: r.Symbol ?? string.Empty,
                PublishedDate: DateTime.TryParse(r.PublishedDate, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var pd) ? pd : default,
                Publisher: r.Publisher ?? string.Empty,
                Title: r.Title ?? string.Empty,
                Image: NullIfEmpty(r.Image),
                Site: r.Site ?? string.Empty,
                Text: NullIfEmpty(r.Text),
                Url: r.Url ?? string.Empty
            )).Where(x => !string.IsNullOrEmpty(x.Symbol) && !string.IsNullOrEmpty(x.Url))
              .ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<FmpStockNewsData>> GetStockNewsByTickerAsync(
        string ticker, int page = 0, int limit = 100, string? from = null, string? to = null, CancellationToken ct = default)
    {
        var url = $"/stable/news/stock?symbols={ticker}&page={page}&limit={limit}&apikey={_apiKey}";
        if (!string.IsNullOrEmpty(from)) url += $"&from={from}";
        if (!string.IsNullOrEmpty(to)) url += $"&to={to}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpStockNewsResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items.Select(r => new FmpStockNewsData(
                Symbol: r.Symbol ?? string.Empty,
                PublishedDate: DateTime.TryParse(r.PublishedDate, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var pd) ? pd : default,
                Publisher: r.Publisher ?? string.Empty,
                Title: r.Title ?? string.Empty,
                Image: NullIfEmpty(r.Image),
                Site: r.Site ?? string.Empty,
                Text: NullIfEmpty(r.Text),
                Url: r.Url ?? string.Empty
            )).Where(x => !string.IsNullOrEmpty(x.Symbol) && !string.IsNullOrEmpty(x.Url))
              .ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<FmpPressReleaseData>> GetPressReleasesAsync(
        int page = 0, int limit = 100, CancellationToken ct = default)
    {
        var url = $"/stable/news/press-releases-latest?page={page}&limit={limit}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpStockNewsResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items.Select(r => new FmpPressReleaseData(
                Symbol: r.Symbol ?? string.Empty,
                PublishedDate: DateTime.TryParse(r.PublishedDate, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var pd) ? pd : default,
                Publisher: r.Publisher ?? string.Empty,
                Title: r.Title ?? string.Empty,
                Image: NullIfEmpty(r.Image),
                Site: r.Site ?? string.Empty,
                Text: NullIfEmpty(r.Text),
                Url: r.Url ?? string.Empty
            )).Where(x => !string.IsNullOrEmpty(x.Symbol) && !string.IsNullOrEmpty(x.Url))
              .ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<FmpPressReleaseData>> GetPressReleasesByTickerAsync(
        string ticker, int page = 0, int limit = 100, string? from = null, string? to = null, CancellationToken ct = default)
    {
        var url = $"/stable/news/press-releases?symbols={ticker}&page={page}&limit={limit}&apikey={_apiKey}";
        if (!string.IsNullOrEmpty(from)) url += $"&from={from}";
        if (!string.IsNullOrEmpty(to)) url += $"&to={to}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpStockNewsResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items.Select(r => new FmpPressReleaseData(
                Symbol: r.Symbol ?? string.Empty,
                PublishedDate: DateTime.TryParse(r.PublishedDate, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var pd) ? pd : default,
                Publisher: r.Publisher ?? string.Empty,
                Title: r.Title ?? string.Empty,
                Image: NullIfEmpty(r.Image),
                Site: r.Site ?? string.Empty,
                Text: NullIfEmpty(r.Text),
                Url: r.Url ?? string.Empty
            )).Where(x => !string.IsNullOrEmpty(x.Symbol) && !string.IsNullOrEmpty(x.Url))
              .ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<FmpInsiderTradeData>> GetInsiderTradingLatestAsync(
        int page = 0, int limit = 100, CancellationToken ct = default)
    {
        var url = $"/stable/insider-trading/latest?page={page}&limit={limit}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpInsiderTradeResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items.Select(MapInsiderTrade)
                .Where(x => !string.IsNullOrEmpty(x.Symbol) && !string.IsNullOrEmpty(x.Url))
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<FmpInsiderTradeData>> GetInsiderTradingSearchAsync(
        string symbol, int page = 0, int limit = 100, CancellationToken ct = default)
    {
        var url = $"/stable/insider-trading/search?symbol={symbol}&page={page}&limit={limit}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpInsiderTradeResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items.Select(MapInsiderTrade)
                .Where(x => !string.IsNullOrEmpty(x.Symbol) && !string.IsNullOrEmpty(x.Url))
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<FmpAnalystEstimateData>> GetAnalystEstimatesAsync(
        string symbol, string period = "annual", int limit = 10, CancellationToken ct = default)
    {
        var url = $"/stable/analyst-estimates?symbol={symbol}&period={period}&limit={limit}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpAnalystEstimateResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items.Select(r => new FmpAnalystEstimateData(
                Symbol: r.Symbol ?? string.Empty,
                Date: DateOnly.Parse(r.Date),
                RevenueLow: r.RevenueLow ?? 0m,
                RevenueHigh: r.RevenueHigh ?? 0m,
                RevenueAvg: r.RevenueAvg ?? 0m,
                EbitdaLow: r.EbitdaLow ?? 0m,
                EbitdaHigh: r.EbitdaHigh ?? 0m,
                EbitdaAvg: r.EbitdaAvg ?? 0m,
                EbitLow: r.EbitLow ?? 0m,
                EbitHigh: r.EbitHigh ?? 0m,
                EbitAvg: r.EbitAvg ?? 0m,
                NetIncomeLow: r.NetIncomeLow ?? 0m,
                NetIncomeHigh: r.NetIncomeHigh ?? 0m,
                NetIncomeAvg: r.NetIncomeAvg ?? 0m,
                SgaExpenseLow: r.SgaExpenseLow ?? 0m,
                SgaExpenseHigh: r.SgaExpenseHigh ?? 0m,
                SgaExpenseAvg: r.SgaExpenseAvg ?? 0m,
                EpsAvg: r.EpsAvg ?? 0m,
                EpsHigh: r.EpsHigh ?? 0m,
                EpsLow: r.EpsLow ?? 0m,
                NumAnalystsRevenue: r.NumAnalystsRevenue ?? 0,
                NumAnalystsEps: r.NumAnalystsEps ?? 0
            )).Where(x => !string.IsNullOrEmpty(x.Symbol)).ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<FmpHistoricalPriceData>> GetHistoricalPriceEodAsync(
        string symbol, string from, string to, CancellationToken ct = default)
    {
        var url = $"/stable/historical-price-eod/light?symbol={Uri.EscapeDataString(symbol)}&from={from}&to={to}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpHistoricalPriceEodResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items.Select(r => new FmpHistoricalPriceData(
                Date: DateOnly.Parse(r.Date),
                Price: Clamp(r.Price, 18, 4),
                Volume: r.Volume ?? 0
            )).ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<FmpGradesConsensusData?> GetGradesConsensusAsync(
        string symbol, CancellationToken ct = default)
    {
        var url = $"/stable/grades-consensus?symbol={symbol}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return null;

            var items = await response.Content.ReadFromJsonAsync<List<FmpGradesConsensusResponseDto>>(ct);
            if (items is null || items.Count == 0) return null;

            var r = items[0];
            return new FmpGradesConsensusData(
                StrongBuy: r.StrongBuy ?? 0,
                Buy: r.Buy ?? 0,
                Hold: r.Hold ?? 0,
                Sell: r.Sell ?? 0,
                StrongSell: r.StrongSell ?? 0,
                Consensus: r.Consensus ?? string.Empty
            );
        }
        catch
        {
            return null;
        }
    }

    public async Task<FmpPriceTargetConsensusData?> GetPriceTargetConsensusAsync(
        string symbol, CancellationToken ct = default)
    {
        var url = $"/stable/price-target-consensus?symbol={symbol}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return null;

            var items = await response.Content.ReadFromJsonAsync<List<FmpPriceTargetConsensusResponseDto>>(ct);
            if (items is null || items.Count == 0) return null;

            var r = items[0];
            return new FmpPriceTargetConsensusData(
                TargetHigh: r.TargetHigh ?? 0m,
                TargetLow: r.TargetLow ?? 0m,
                TargetConsensus: r.TargetConsensus ?? 0m,
                TargetMedian: r.TargetMedian ?? 0m
            );
        }
        catch
        {
            return null;
        }
    }

    public async Task<List<FmpInstitutional13FDateData>> GetInstitutional13FDatesAsync(
        string cik, CancellationToken ct = default)
    {
        var url = $"/stable/institutional-ownership/dates?cik={cik}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpInstitutional13FDatesResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items
                // 13F filings began in 1978 (SEC Section 13(f) regulation). Bound the upper end too
                // in case FMP ever returns a corrupted year.
                .Where(r => r.Year is >= 1978 and < 2100 && r.Quarter is >= 1 and <= 4)
                .Select(r => new FmpInstitutional13FDateData(
                    Year: r.Year,
                    Quarter: r.Quarter,
                    Date: DateTime.TryParse(r.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null
                ))
                .OrderByDescending(d => d.Year)
                .ThenByDescending(d => d.Quarter)
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<FmpInstitutional13FLatestFilingData>> GetInstitutional13FLatestFilingsAsync(
        int page, int limit = 100, CancellationToken ct = default)
    {
        var url = $"/stable/institutional-ownership/latest?page={page}&limit={limit}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpInstitutional13FLatestFilingResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items
                .Where(r => !string.IsNullOrWhiteSpace(r.Cik))
                .Select(r => DateOnly.TryParse(r.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var period)
                    ? new FmpInstitutional13FLatestFilingData(
                        Cik: r.Cik!,
                        Name: r.Name ?? string.Empty,
                        PeriodDate: period,
                        FilingDate: ParseUtc(r.FilingDate),
                        AcceptedDate: ParseUtc(r.AcceptedDate),
                        FormType: r.FormType ?? "13F-HR")
                    : null)
                .Where(r => r is not null)
                .Select(r => r!)
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    // Feed timestamps arrive as "2026-01-08 15:23:04" with no offset; they're SEC EDGAR
    // times treated as UTC for ordering purposes (per-second precision doesn't matter here).
    private static DateTime? ParseUtc(string? value) =>
        DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? DateTime.SpecifyKind(d, DateTimeKind.Utc)
            : null;

    public async Task<List<FmpStockInstitutionalHolderData>> GetStockInstitutionalHoldersAsync(
        string symbol, int year, int quarter, int page, int limit = 100, CancellationToken ct = default)
    {
        var url = $"/stable/institutional-ownership/extract-analytics/holder?symbol={symbol}&year={year}&quarter={quarter}&page={page}&limit={limit}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpStockInstitutionalHolderResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items
                .Where(r => !string.IsNullOrWhiteSpace(r.Cik) && !string.IsNullOrWhiteSpace(r.SecurityCusip))
                .Select(r => new FmpStockInstitutionalHolderData(
                    Cik: r.Cik!,
                    InvestorName: r.InvestorName ?? string.Empty,
                    Cusip: r.SecurityCusip!,
                    PutCallShare: NormalizePutCallShare(r.PutCallShare),
                    Shares: Clamp(r.SharesNumber, 24, 4),
                    SharesDelta: ClampNullable(r.ChangeInSharesNumber, 24, 4),
                    ValueUsd: Clamp(r.MarketValue, 24, 2),
                    WeightPct: ClampNullable(r.Weight, 18, 6),
                    ChangeInWeightPct: ClampNullable(r.ChangeInWeight, 18, 6),
                    IsNew: r.IsNew,
                    IsSoldOut: r.IsSoldOut,
                    OwnershipPct: ClampNullable(r.Ownership, 18, 6),
                    AvgPricePaid: ClampNullable(r.AvgPricePaid, 18, 4),
                    QuarterEndPrice: ClampNullable(r.QuarterEndPrice, 18, 4)
                ))
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<FmpStockPositionsSummaryData?> GetStockPositionsSummaryAsync(
        string symbol, int year, int quarter, CancellationToken ct = default)
    {
        var url = $"/stable/institutional-ownership/symbol-positions-summary?symbol={symbol}&year={year}&quarter={quarter}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return null;

            var items = await response.Content.ReadFromJsonAsync<List<FmpStockPositionsSummaryResponseDto>>(ct);
            var r = items?.FirstOrDefault();
            if (r is null) return null;

            return new FmpStockPositionsSummaryData(
                Symbol: r.Symbol ?? symbol,
                InvestorsHolding: r.InvestorsHolding,
                InvestorsHoldingChange: r.InvestorsHoldingChange,
                NumberOf13FShares: ClampNullable(r.NumberOf13Fshares, 24, 4),
                TotalInvested: ClampNullable(r.TotalInvested, 24, 2),
                OwnershipPercent: ClampNullable(r.OwnershipPercent, 18, 6),
                NewPositions: r.NewPositions,
                IncreasedPositions: r.IncreasedPositions,
                ClosedPositions: r.ClosedPositions,
                ReducedPositions: r.ReducedPositions,
                TotalCalls: ClampNullable(r.TotalCalls, 24, 4),
                TotalPuts: ClampNullable(r.TotalPuts, 24, 4),
                PutCallRatio: ClampNullable(r.PutCallRatio, 18, 6)
            );
        }
        catch
        {
            return null;
        }
    }

    public async Task<FmpInstitutional13FPerformanceData?> GetInstitutional13FPerformanceAsync(
        string cik, CancellationToken ct = default)
    {
        var url = $"/stable/institutional-ownership/holder-performance-summary?cik={cik}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return null;

            var items = await response.Content.ReadFromJsonAsync<List<FmpInstitutional13FPerformanceResponseDto>>(ct);
            if (items is null || items.Count == 0) return null;

            // One row per reported quarter, newest first; the scalar summary fields
            // are read off the latest row, the per-quarter series keeps every row.
            var points = items
                .Select(p => DateOnly.TryParse(p.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var pd)
                    ? new FmpInstitutional13FPerformancePointData(
                        Date: pd,
                        ReturnPct: ClampDoubleNullable(p.PerformancePercentage, 18, 6),
                        VsSpyPct: ClampDoubleNullable(p.PerformanceRelativeToSP500Percentage, 18, 6),
                        MarketValue: ClampDoubleNullable(p.MarketValue, 24, 2))
                    : null)
                .Where(p => p is not null)
                .Select(p => p!)
                .ToList();

            var r = items[0];
            return new FmpInstitutional13FPerformanceData(
                Cik: cik,
                // AUM in whole dollars; marketValue is real money (never near long range),
                // so truncating the fractional cents to long is safe.
                PortfolioSize: (long)(r.MarketValue ?? 0),
                PositionsCount: r.PortfolioSize ?? 0,
                AverageHoldingPeriodQuarters: ClampDoubleNullable(r.AverageHoldingPeriod, 18, 6),
                Turnover: ClampDoubleNullable(r.Turnover, 18, 6),
                Performance1Year: ClampDoubleNullable(r.PerformancePercentage1year, 18, 6),
                Performance3Year: ClampDoubleNullable(r.PerformancePercentage3year, 18, 6),
                Performance5Year: ClampDoubleNullable(r.PerformancePercentage5year, 18, 6),
                PerformanceSinceInception: ClampDoubleNullable(r.PerformanceSinceInceptionPercentage, 18, 6),
                PerfVsSpy1Year: ClampDoubleNullable(r.Performance1yearRelativeToSP500Percentage, 18, 6),
                PerfVsSpy3Year: ClampDoubleNullable(r.Performance3yearRelativeToSP500Percentage, 18, 6),
                PerfVsSpy5Year: ClampDoubleNullable(r.Performance5yearRelativeToSP500Percentage, 18, 6),
                PerfVsSpySinceInception: ClampDoubleNullable(r.PerformanceSinceInceptionRelativeToSP500Percentage, 18, 6),
                LastFilingDate: DateTime.TryParse(r.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null,
                Points: points
            );
        }
        catch
        {
            return null;
        }
    }

    public async Task<List<FmpInstitutional13FSectorData>> GetInstitutional13FSectorsAsync(
        string cik, int year, int quarter, CancellationToken ct = default)
    {
        var url = $"/stable/institutional-ownership/holder-industry-breakdown?cik={cik}&year={year}&quarter={quarter}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpInstitutional13FSectorResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items
                .Where(r => !string.IsNullOrWhiteSpace(r.IndustryTitle))
                .Select(r => new FmpInstitutional13FSectorData(
                    Cik: cik,
                    Year: year,
                    Quarter: quarter,
                    IndustryTitle: r.IndustryTitle!,
                    Weight: Clamp(r.Weight, 18, 6),
                    LastWeight: Clamp(r.LastWeight, 18, 6),
                    ChangeInWeight: Clamp(r.ChangeInWeight, 18, 6),
                    Performance: ClampNullable(r.Performance, 18, 6)
                ))
                .OrderByDescending(s => s.Weight)
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<FmpInstitutionalOwnershipListItemData>> GetInstitutionalOwnershipListAsync(
        CancellationToken ct = default)
    {
        var url = $"/api/v4/institutional-ownership/list?apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpInstitutionalOwnershipListResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items
                .Where(r => !string.IsNullOrWhiteSpace(r.Cik) && !string.IsNullOrWhiteSpace(r.Name))
                .Select(r => new FmpInstitutionalOwnershipListItemData(
                    Cik: r.Cik!,
                    Name: r.Name!
                ))
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<FmpInstitutional13FPortfolioHoldingData>> GetInstitutional13FPortfolioHoldingsAsync(
        string cik, DateOnly date, CancellationToken ct = default)
    {
        var dateStr = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var results = new List<FmpInstitutional13FPortfolioHoldingData>();

        for (var page = 0; page < 100; page++)
        {
            var url = $"/api/v4/institutional-ownership/portfolio-holdings?cik={cik}&date={dateStr}&page={page}&apikey={_apiKey}";

            List<FmpInstitutional13FPortfolioHoldingsResponseDto>? items;
            try
            {
                var response = await _httpClient.GetAsync(url, ct);
                if (!response.IsSuccessStatusCode) break;

                items = await response.Content.ReadFromJsonAsync<List<FmpInstitutional13FPortfolioHoldingsResponseDto>>(ct);
            }
            catch
            {
                break;
            }

            if (items is null || items.Count == 0) break;

            foreach (var r in items)
            {
                if (string.IsNullOrWhiteSpace(r.SecurityCusip)) continue;
                if (!DateOnly.TryParse(r.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var rowDate)) continue;

                results.Add(new FmpInstitutional13FPortfolioHoldingData(
                    Date: rowDate,
                    Cik: r.Cik ?? cik,
                    FilingDate: DateOnly.TryParse(r.FilingDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fd) ? fd : null,
                    Symbol: r.Symbol ?? string.Empty,
                    SecurityName: r.SecurityName ?? string.Empty,
                    Cusip: r.SecurityCusip!,
                    PutCallShare: NormalizePutCallShare(r.PutCallShare),
                    Shares: Clamp(r.SharesNumber, 24, 4),
                    LastShares: ClampNullable(r.LastSharesNumber, 24, 4),
                    SharesDelta: ClampNullable(r.ChangeInSharesNumber, 24, 4),
                    ValueUsd: Clamp(r.MarketValue, 24, 2),
                    LastValueUsd: ClampNullable(r.LastMarketValue, 24, 2),
                    ChangeInValueUsd: ClampNullable(r.ChangeInMarketValue, 24, 2),
                    WeightPct: Clamp(r.Weight, 18, 6),
                    LastWeightPct: ClampNullable(r.LastWeight, 18, 6),
                    ChangeInWeightPct: ClampNullable(r.ChangeInWeight, 18, 6),
                    IsNew: r.IsNew,
                    IsSoldOut: r.IsSoldOut,
                    FirstAdded: DateOnly.TryParse(r.FirstAdded, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fa) ? fa : null,
                    HoldingPeriodQuarters: r.HoldingPeriod,
                    OwnershipPct: ClampNullable(r.Ownership, 18, 6),
                    ChangeInOwnershipPct: ClampNullable(r.ChangeInOwnership, 18, 6),
                    AvgPricePaid: ClampNullable(r.AvgPricePaid, 18, 4),
                    IndustryTitle: NullIfEmpty(r.IndustryTitle),
                    QuarterEndPrice: ClampNullable(r.QuarterEndPrice, 18, 4)
                ));
            }

            if (items.Count < 100) break;
        }

        return results;
    }

    public async Task<List<FmpSymbolChangeItemData>> GetSymbolChangeListAsync(
        int limit, CancellationToken ct = default)
    {
        // /stable/symbol-change defaults to the ~100 most-recent renames; the caller sets the
        // window. The scheduled import passes 10000 to pull the ENTIRE history every run
        // (append-only + deduped, so it's idempotent and a missed run never drops old renames).
        var url = $"/stable/symbol-change?limit={limit}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpSymbolChangeResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items
                .Where(r => !string.IsNullOrWhiteSpace(r.OldSymbol) && !string.IsNullOrWhiteSpace(r.NewSymbol))
                .Select(r => new FmpSymbolChangeItemData(
                    Date: DateOnly.TryParse(r.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : default,
                    Name: r.CompanyName ?? string.Empty,
                    OldSymbol: r.OldSymbol!.Trim().ToUpperInvariant(),
                    NewSymbol: r.NewSymbol!.Trim().ToUpperInvariant()
                ))
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<FmpKeyMetricsData>> GetKeyMetricsAsync(string symbol, int limit = 10, string period = "annual", CancellationToken ct = default)
    {
        var url = $"/stable/key-metrics?symbol={symbol}&limit={limit}&period={period}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpKeyMetricsResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items
                .Where(r => !string.IsNullOrEmpty(r.Symbol) && !string.IsNullOrEmpty(r.Period))
                .Select(r => new FmpKeyMetricsData(
                    Symbol: r.Symbol!,
                    Date: DateTime.TryParse(r.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : default,
                    FiscalYear: int.TryParse(r.FiscalYear, out var fy) ? fy : 0,
                    Period: r.Period!,
                    ReportedCurrency: r.ReportedCurrency ?? "USD",
                    MarketCap: Clamp(r.MarketCap, 24, 2),
                    EnterpriseValue: Clamp(r.EnterpriseValue, 24, 2),
                    EvToSales: Clamp(r.EvToSales, 18, 6),
                    EvToOperatingCashFlow: Clamp(r.EvToOperatingCashFlow, 18, 6),
                    EvToFreeCashFlow: Clamp(r.EvToFreeCashFlow, 18, 6),
                    EvToEbitda: Clamp(r.EvToEBITDA, 18, 6),
                    NetDebtToEbitda: Clamp(r.NetDebtToEBITDA, 18, 6),
                    CurrentRatio: Clamp(r.CurrentRatio, 18, 6),
                    IncomeQuality: Clamp(r.IncomeQuality, 18, 6),
                    GrahamNumber: Clamp(r.GrahamNumber, 18, 4),
                    GrahamNetNet: Clamp(r.GrahamNetNet, 18, 4),
                    TaxBurden: Clamp(r.TaxBurden, 18, 6),
                    InterestBurden: Clamp(r.InterestBurden, 18, 6),
                    WorkingCapital: Clamp(r.WorkingCapital, 24, 2),
                    InvestedCapital: Clamp(r.InvestedCapital, 24, 2),
                    ReturnOnAssets: Clamp(r.ReturnOnAssets, 18, 6),
                    OperatingReturnOnAssets: Clamp(r.OperatingReturnOnAssets, 18, 6),
                    ReturnOnTangibleAssets: Clamp(r.ReturnOnTangibleAssets, 18, 6),
                    ReturnOnEquity: Clamp(r.ReturnOnEquity, 18, 6),
                    ReturnOnInvestedCapital: Clamp(r.ReturnOnInvestedCapital, 18, 6),
                    ReturnOnCapitalEmployed: Clamp(r.ReturnOnCapitalEmployed, 18, 6),
                    EarningsYield: Clamp(r.EarningsYield, 18, 6),
                    FreeCashFlowYield: Clamp(r.FreeCashFlowYield, 18, 6),
                    CapexToOperatingCashFlow: Clamp(r.CapexToOperatingCashFlow, 18, 6),
                    CapexToDepreciation: Clamp(r.CapexToDepreciation, 18, 6),
                    CapexToRevenue: Clamp(r.CapexToRevenue, 18, 6),
                    SgaToRevenue: Clamp(r.SalesGeneralAndAdministrativeToRevenue, 18, 6),
                    RndToRevenue: Clamp(r.ResearchAndDevelopementToRevenue, 18, 6),
                    StockBasedCompensationToRevenue: Clamp(r.StockBasedCompensationToRevenue, 18, 6),
                    IntangiblesToTotalAssets: Clamp(r.IntangiblesToTotalAssets, 18, 6),
                    AverageReceivables: Clamp(r.AverageReceivables, 24, 2),
                    AveragePayables: Clamp(r.AveragePayables, 24, 2),
                    AverageInventory: Clamp(r.AverageInventory, 24, 2),
                    DaysOfSalesOutstanding: Clamp(r.DaysOfSalesOutstanding, 18, 6),
                    DaysOfPayablesOutstanding: Clamp(r.DaysOfPayablesOutstanding, 18, 6),
                    DaysOfInventoryOutstanding: Clamp(r.DaysOfInventoryOutstanding, 18, 6),
                    OperatingCycle: Clamp(r.OperatingCycle, 18, 6),
                    CashConversionCycle: Clamp(r.CashConversionCycle, 18, 6),
                    FreeCashFlowToEquity: Clamp(r.FreeCashFlowToEquity, 24, 2),
                    FreeCashFlowToFirm: Clamp(r.FreeCashFlowToFirm, 24, 2),
                    TangibleAssetValue: Clamp(r.TangibleAssetValue, 24, 2),
                    NetCurrentAssetValue: Clamp(r.NetCurrentAssetValue, 24, 2)
                )).ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<FmpRatiosData>> GetRatiosAsync(
        string symbol, int limit = 10, string period = "annual", CancellationToken ct = default)
    {
        var url = $"/stable/ratios?symbol={symbol}&limit={limit}&period={period}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpRatiosResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items
                .Where(r => !string.IsNullOrEmpty(r.Symbol) && !string.IsNullOrEmpty(r.Period))
                .Select(r => new FmpRatiosData(
                    Symbol: r.Symbol!,
                    Date: DateTime.TryParse(r.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : default,
                    FiscalYear: int.TryParse(r.FiscalYear, out var fy) ? fy : 0,
                    Period: r.Period!,
                    ReportedCurrency: r.ReportedCurrency ?? "USD",
                    GrossProfitMargin: Clamp(r.GrossProfitMargin, 18, 6),
                    EbitMargin: Clamp(r.EbitMargin, 18, 6),
                    EbitdaMargin: Clamp(r.EbitdaMargin, 18, 6),
                    OperatingProfitMargin: Clamp(r.OperatingProfitMargin, 18, 6),
                    PretaxProfitMargin: Clamp(r.PretaxProfitMargin, 18, 6),
                    ContinuousOperationsProfitMargin: Clamp(r.ContinuousOperationsProfitMargin, 18, 6),
                    NetProfitMargin: Clamp(r.NetProfitMargin, 18, 6),
                    BottomLineProfitMargin: Clamp(r.BottomLineProfitMargin, 18, 6),
                    ReceivablesTurnover: Clamp(r.ReceivablesTurnover, 18, 6),
                    PayablesTurnover: Clamp(r.PayablesTurnover, 18, 6),
                    InventoryTurnover: Clamp(r.InventoryTurnover, 18, 6),
                    FixedAssetTurnover: Clamp(r.FixedAssetTurnover, 18, 6),
                    AssetTurnover: Clamp(r.AssetTurnover, 18, 6),
                    CurrentRatio: Clamp(r.CurrentRatio, 18, 6),
                    QuickRatio: Clamp(r.QuickRatio, 18, 6),
                    SolvencyRatio: Clamp(r.SolvencyRatio, 18, 6),
                    CashRatio: Clamp(r.CashRatio, 18, 6),
                    PriceToEarningsRatio: Clamp(r.PriceToEarningsRatio, 18, 6),
                    PriceToEarningsGrowthRatio: Clamp(r.PriceToEarningsGrowthRatio, 18, 6),
                    ForwardPriceToEarningsGrowthRatio: Clamp(r.ForwardPriceToEarningsGrowthRatio, 18, 6),
                    PriceToBookRatio: Clamp(r.PriceToBookRatio, 18, 6),
                    PriceToSalesRatio: Clamp(r.PriceToSalesRatio, 18, 6),
                    PriceToFreeCashFlowRatio: Clamp(r.PriceToFreeCashFlowRatio, 18, 6),
                    PriceToOperatingCashFlowRatio: Clamp(r.PriceToOperatingCashFlowRatio, 18, 6),
                    DebtToAssetsRatio: Clamp(r.DebtToAssetsRatio, 18, 6),
                    DebtToEquityRatio: Clamp(r.DebtToEquityRatio, 18, 6),
                    DebtToCapitalRatio: Clamp(r.DebtToCapitalRatio, 18, 6),
                    LongTermDebtToCapitalRatio: Clamp(r.LongTermDebtToCapitalRatio, 18, 6),
                    FinancialLeverageRatio: Clamp(r.FinancialLeverageRatio, 18, 6),
                    WorkingCapitalTurnoverRatio: Clamp(r.WorkingCapitalTurnoverRatio, 18, 6),
                    OperatingCashFlowRatio: Clamp(r.OperatingCashFlowRatio, 18, 6),
                    OperatingCashFlowSalesRatio: Clamp(r.OperatingCashFlowSalesRatio, 18, 6),
                    FreeCashFlowOperatingCashFlowRatio: Clamp(r.FreeCashFlowOperatingCashFlowRatio, 18, 6),
                    DebtServiceCoverageRatio: Clamp(r.DebtServiceCoverageRatio, 18, 6),
                    InterestCoverageRatio: Clamp(r.InterestCoverageRatio, 18, 6),
                    ShortTermOperatingCashFlowCoverageRatio: Clamp(r.ShortTermOperatingCashFlowCoverageRatio, 18, 6),
                    OperatingCashFlowCoverageRatio: Clamp(r.OperatingCashFlowCoverageRatio, 18, 6),
                    CapitalExpenditureCoverageRatio: Clamp(r.CapitalExpenditureCoverageRatio, 18, 6),
                    DividendPaidAndCapexCoverageRatio: Clamp(r.DividendPaidAndCapexCoverageRatio, 18, 6),
                    DividendPayoutRatio: Clamp(r.DividendPayoutRatio, 18, 6),
                    DividendYield: Clamp(r.DividendYield, 18, 6),
                    DividendYieldPercentage: Clamp(r.DividendYieldPercentage, 18, 6),
                    RevenuePerShare: Clamp(r.RevenuePerShare, 18, 6),
                    NetIncomePerShare: Clamp(r.NetIncomePerShare, 18, 6),
                    InterestDebtPerShare: Clamp(r.InterestDebtPerShare, 18, 6),
                    CashPerShare: Clamp(r.CashPerShare, 18, 6),
                    BookValuePerShare: Clamp(r.BookValuePerShare, 18, 6),
                    TangibleBookValuePerShare: Clamp(r.TangibleBookValuePerShare, 18, 6),
                    ShareholdersEquityPerShare: Clamp(r.ShareholdersEquityPerShare, 18, 6),
                    OperatingCashFlowPerShare: Clamp(r.OperatingCashFlowPerShare, 18, 6),
                    CapexPerShare: Clamp(r.CapexPerShare, 18, 6),
                    FreeCashFlowPerShare: Clamp(r.FreeCashFlowPerShare, 18, 6),
                    NetIncomePerEbt: Clamp(r.NetIncomePerEBT, 18, 6),
                    EbtPerEbit: Clamp(r.EbtPerEbit, 18, 6),
                    PriceToFairValue: Clamp(r.PriceToFairValue, 18, 6),
                    DebtToMarketCap: Clamp(r.DebtToMarketCap, 18, 6),
                    EffectiveTaxRate: Clamp(r.EffectiveTaxRate, 18, 6),
                    EnterpriseValueMultiple: Clamp(r.EnterpriseValueMultiple, 18, 6)
                )).ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<FmpEarningsCalendarData>> GetEarningsCalendarAsync(
        DateOnly from, DateOnly to, int page = 0, CancellationToken ct = default)
    {
        var url = $"/stable/earnings-calendar?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&page={page}&apikey={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return [];

            var items = await response.Content.ReadFromJsonAsync<List<FmpEarningsCalendarResponseDto>>(ct);
            if (items is null || items.Count == 0) return [];

            return items
                .Where(r => !string.IsNullOrWhiteSpace(r.Symbol))
                .Select(r => new FmpEarningsCalendarData(
                    Symbol: r.Symbol!.Trim(),
                    Date: DateOnly.TryParse(r.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : default,
                    EpsActual: r.EpsActual.HasValue ? ClampToPrecision(r.EpsActual.Value, 18, 6) : null,
                    EpsEstimated: r.EpsEstimated.HasValue ? ClampToPrecision(r.EpsEstimated.Value, 18, 6) : null,
                    RevenueActual: r.RevenueActual.HasValue ? ClampToPrecision(r.RevenueActual.Value, 24, 2) : null,
                    RevenueEstimated: r.RevenueEstimated.HasValue ? ClampToPrecision(r.RevenueEstimated.Value, 24, 2) : null,
                    AnnouncementTime: NullIfEmpty(r.Time),
                    LastUpdated: DateOnly.TryParse(r.LastUpdated, CultureInfo.InvariantCulture, DateTimeStyles.None, out var lu) ? lu : null
                )).ToList();
        }
        catch
        {
            return [];
        }
    }

    private static FmpInsiderTradeData MapInsiderTrade(FmpInsiderTradeResponseDto r) => new(
        Symbol: r.Symbol ?? string.Empty,
        FilingDate: DateTime.TryParse(r.FilingDate, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var fd) ? fd : default,
        TransactionDate: DateTime.TryParse(r.TransactionDate, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var td) ? td : default,
        ReportingCik: r.ReportingCik ?? string.Empty,
        CompanyCik: NullIfEmpty(r.CompanyCik),
        TransactionType: r.TransactionType ?? string.Empty,
        SecuritiesOwned: r.SecuritiesOwned ?? 0,
        ReportingName: r.ReportingName ?? string.Empty,
        TypeOfOwner: r.TypeOfOwner ?? string.Empty,
        AcquisitionOrDisposition: r.AcquisitionOrDisposition ?? string.Empty,
        DirectOrIndirect: r.DirectOrIndirect ?? string.Empty,
        FormType: r.FormType ?? string.Empty,
        SecuritiesTransacted: r.SecuritiesTransacted ?? 0,
        Price: r.Price ?? 0m,
        SecurityName: NullIfEmpty(r.SecurityName),
        Url: r.Url ?? string.Empty
    );

    private static decimal ParseDecimal(string? value, int precision = 24, int scale = 2)
    {
        if (string.IsNullOrWhiteSpace(value) || value.ToLower() == "infinity") return 0m;
        try
        {
            var parsed = decimal.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
            return ClampToPrecision(parsed, precision, scale);
        }
        catch
        {
            return 0m;
        }
    }

    private static decimal Clamp(decimal? value, int precision = 24, int scale = 2)
        => value.HasValue ? ClampToPrecision(value.Value, precision, scale) : 0m;

    // Nullable variant: preserves null instead of substituting 0m. Use for output fields that
    // are genuinely optional (e.g. FMP premium-gated fields, sparse metrics).
    private static decimal? ClampNullable(decimal? value, int precision, int scale)
        => value.HasValue ? ClampToPrecision(value.Value, precision, scale) : null;

    // double variant for FMP fields that can arrive as out-of-decimal-range garbage
    // (e.g. performanceSinceInceptionPercentage = 6.24E+30). Parsing these as `double`
    // avoids the deserialization overflow; anything NaN/Infinity/beyond the column's
    // range is treated as "no data" (null) rather than clamped to a bogus max, so one
    // broken field never discards the rest of the row.
    private static decimal? ClampDoubleNullable(double? value, int precision, int scale)
    {
        if (!value.HasValue || double.IsNaN(value.Value) || double.IsInfinity(value.Value)) return null;
        var max = MaxForPrecision(precision, scale);
        if (value.Value > (double)max || value.Value < -(double)max) return null;
        return ClampToPrecision((decimal)value.Value, precision, scale);
    }

    private static decimal MaxForPrecision(int precision, int scale)
    {
        var max = 1m;
        for (var i = 0; i < precision - scale; i++) max *= 10;
        max -= new decimal(1, 0, 0, false, (byte)scale); // smallest unit: 0.01 for scale=2, 0.000001 for scale=6
        return max;
    }

    private static decimal ClampToPrecision(decimal value, int precision, int scale)
    {
        value = Math.Round(value, scale, MidpointRounding.AwayFromZero);

        var max = MaxForPrecision(precision, scale);
        if (value > max) return max;
        if (value < -max) return -max;

        return value;
    }

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    // FMP returns "PUT", "CALL", "Share", or empty string on /extract. Normalize empty to
    // "COMMON" so the field can participate in the composite unique key on InvestorPortfolio.
    private static string NormalizePutCallShare(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "COMMON";
        var trimmed = value.Trim().ToUpperInvariant();
        return trimmed == "SHARE" ? "COMMON" : trimmed;
    }

    private static CsvConfiguration CreateCsvConfig() => new(CultureInfo.InvariantCulture)
    {
        PrepareHeaderForMatch = args => args.Header.ToLower(),
        MissingFieldFound = null,
        HeaderValidated = null,
        BadDataFound = null
    };
    
    public async Task<List<FmpKeyMetricsTtmData>> GetBulkKeyMetricsTtmAsync(CancellationToken ct = default)
    {
        var url = $"/stable/key-metrics-ttm-bulk?apikey={_apiKey}";

        using var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode) return [];

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, CreateCsvConfig());

        var records = csv.GetRecords<FmpKeyMetricsTtmResponseDto>().ToList();

        return records.Count == 0
            ? []
            : records.Select(MapKeyMetricsTtm).ToList();
    }

    public async Task<List<FmpRatiosTtmData>> GetBulkRatiosTtmAsync(CancellationToken ct = default)
    {
        var url = $"/stable/ratios-ttm-bulk?apikey={_apiKey}";

        using var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode) return [];

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, CreateCsvConfig());

        var records = csv.GetRecords<FmpRatiosTtmResponseDto>().ToList();

        return records.Count == 0
            ? []
            : records.Select(MapRatiosTtm).ToList();
    }

    private static FmpRatiosTtmData MapRatiosTtm(FmpRatiosTtmResponseDto r) => new(
        Symbol: r.Symbol,

        // Profitability margins
        GrossProfitMargin: ParseDecimal(r.GrossProfitMarginTTM, 18, 6),
        EbitMargin: ParseDecimal(r.EbitMarginTTM, 18, 6),
        EbitdaMargin: ParseDecimal(r.EbitdaMarginTTM, 18, 6),
        OperatingProfitMargin: ParseDecimal(r.OperatingProfitMarginTTM, 18, 6),
        PretaxProfitMargin: ParseDecimal(r.PretaxProfitMarginTTM, 18, 6),
        ContinuousOperationsProfitMargin: ParseDecimal(r.ContinuousOperationsProfitMarginTTM, 18, 6),
        NetProfitMargin: ParseDecimal(r.NetProfitMarginTTM, 18, 6),
        BottomLineProfitMargin: ParseDecimal(r.BottomLineProfitMarginTTM, 18, 6),

        // Efficiency / turnover
        ReceivablesTurnover: ParseDecimal(r.ReceivablesTurnoverTTM, 18, 6),
        PayablesTurnover: ParseDecimal(r.PayablesTurnoverTTM, 18, 6),
        InventoryTurnover: ParseDecimal(r.InventoryTurnoverTTM, 18, 6),
        FixedAssetTurnover: ParseDecimal(r.FixedAssetTurnoverTTM, 18, 6),
        AssetTurnover: ParseDecimal(r.AssetTurnoverTTM, 18, 6),

        // Liquidity
        CurrentRatio: ParseDecimal(r.CurrentRatioTTM, 18, 6),
        QuickRatio: ParseDecimal(r.QuickRatioTTM, 18, 6),
        SolvencyRatio: ParseDecimal(r.SolvencyRatioTTM, 18, 6),
        CashRatio: ParseDecimal(r.CashRatioTTM, 18, 6),

        // Valuation
        PriceToEarningsRatio: ParseDecimal(r.PriceToEarningsRatioTTM, 18, 6),
        PriceToEarningsGrowthRatio: ParseDecimal(r.PriceToEarningsGrowthRatioTTM, 18, 6),
        ForwardPriceToEarningsGrowthRatio: ParseDecimal(r.ForwardPriceToEarningsGrowthRatioTTM, 18, 6),
        PriceToBookRatio: ParseDecimal(r.PriceToBookRatioTTM, 18, 6),
        PriceToSalesRatio: ParseDecimal(r.PriceToSalesRatioTTM, 18, 6),
        PriceToFreeCashFlowRatio: ParseDecimal(r.PriceToFreeCashFlowRatioTTM, 18, 6),
        PriceToOperatingCashFlowRatio: ParseDecimal(r.PriceToOperatingCashFlowRatioTTM, 18, 6),

        // Leverage
        DebtToAssetsRatio: ParseDecimal(r.DebtToAssetsRatioTTM, 18, 6),
        DebtToEquityRatio: ParseDecimal(r.DebtToEquityRatioTTM, 18, 6),
        DebtToCapitalRatio: ParseDecimal(r.DebtToCapitalRatioTTM, 18, 6),
        LongTermDebtToCapitalRatio: ParseDecimal(r.LongTermDebtToCapitalRatioTTM, 18, 6),
        FinancialLeverageRatio: ParseDecimal(r.FinancialLeverageRatioTTM, 18, 6),

        // Cash flow
        WorkingCapitalTurnoverRatio: ParseDecimal(r.WorkingCapitalTurnoverRatioTTM, 18, 6),
        OperatingCashFlowRatio: ParseDecimal(r.OperatingCashFlowRatioTTM, 18, 6),
        OperatingCashFlowSalesRatio: ParseDecimal(r.OperatingCashFlowSalesRatioTTM, 18, 6),
        FreeCashFlowOperatingCashFlowRatio: ParseDecimal(r.FreeCashFlowOperatingCashFlowRatioTTM, 18, 6),
        DebtServiceCoverageRatio: ParseDecimal(r.DebtServiceCoverageRatioTTM, 18, 6),
        InterestCoverageRatio: ParseDecimal(r.InterestCoverageRatioTTM, 18, 6),
        ShortTermOperatingCashFlowCoverageRatio: ParseDecimal(r.ShortTermOperatingCashFlowCoverageRatioTTM, 18, 6),
        OperatingCashFlowCoverageRatio: ParseDecimal(r.OperatingCashFlowCoverageRatioTTM, 18, 6),
        CapitalExpenditureCoverageRatio: ParseDecimal(r.CapitalExpenditureCoverageRatioTTM, 18, 6),

        // Dividend
        DividendPaidAndCapexCoverageRatio: ParseDecimal(r.DividendPaidAndCapexCoverageRatioTTM, 18, 6),
        DividendPayoutRatio: ParseDecimal(r.DividendPayoutRatioTTM, 18, 6),
        DividendYield: ParseDecimal(r.DividendYieldTTM, 18, 6),
        DividendPerShare: ParseDecimal(r.DividendPerShareTTM, 18, 6),

        // Per-share metrics
        EnterpriseValue: ParseDecimal(r.EnterpriseValueTTM),
        RevenuePerShare: ParseDecimal(r.RevenuePerShareTTM, 18, 6),
        NetIncomePerShare: ParseDecimal(r.NetIncomePerShareTTM, 18, 6),
        InterestDebtPerShare: ParseDecimal(r.InterestDebtPerShareTTM, 18, 6),
        CashPerShare: ParseDecimal(r.CashPerShareTTM, 18, 6),
        BookValuePerShare: ParseDecimal(r.BookValuePerShareTTM, 18, 6),
        TangibleBookValuePerShare: ParseDecimal(r.TangibleBookValuePerShareTTM, 18, 6),
        ShareholdersEquityPerShare: ParseDecimal(r.ShareholdersEquityPerShareTTM, 18, 6),
        OperatingCashFlowPerShare: ParseDecimal(r.OperatingCashFlowPerShareTTM, 18, 6),
        CapexPerShare: ParseDecimal(r.CapexPerShareTTM, 18, 6),
        FreeCashFlowPerShare: ParseDecimal(r.FreeCashFlowPerShareTTM, 18, 6),

        // Other
        NetIncomePerEbt: ParseDecimal(r.NetIncomePerEBTTTM, 18, 6),
        EbtPerEbit: ParseDecimal(r.EbtPerEbitTTM, 18, 6),
        PriceToFairValue: ParseDecimal(r.PriceToFairValueTTM, 18, 6),
        DebtToMarketCap: ParseDecimal(r.DebtToMarketCapTTM, 18, 6),
        EffectiveTaxRate: ParseDecimal(r.EffectiveTaxRateTTM, 18, 6),
        EnterpriseValueMultiple: ParseDecimal(r.EnterpriseValueMultipleTTM, 18, 6)
    );

    private static FmpKeyMetricsTtmData MapKeyMetricsTtm(FmpKeyMetricsTtmResponseDto r) => new(
        Symbol: r.Symbol,

        // Enterprise value & multiples
        MarketCap: ParseDecimal(r.MarketCap),
        EnterpriseValue: ParseDecimal(r.EnterpriseValueTTM),
        EvToSales: ParseDecimal(r.EvToSalesTTM, 18, 6),
        EvToOperatingCashFlow: ParseDecimal(r.EvToOperatingCashFlowTTM, 18, 6),
        EvToFreeCashFlow: ParseDecimal(r.EvToFreeCashFlowTTM, 18, 6),
        EvToEbitda: ParseDecimal(r.EvToEBITDATTM, 18, 6),
        NetDebtToEbitda: ParseDecimal(r.NetDebtToEBITDATTM, 18, 6),

        // Liquidity
        CurrentRatio: ParseDecimal(r.CurrentRatioTTM, 18, 6),

        // Quality
        IncomeQuality: ParseDecimal(r.IncomeQualityTTM, 18, 6),

        // Graham
        GrahamNumber: ParseDecimal(r.GrahamNumberTTM, 18, 4),
        GrahamNetNet: ParseDecimal(r.GrahamNetNetTTM, 18, 4),

        // Tax & interest burden
        TaxBurden: ParseDecimal(r.TaxBurdenTTM, 18, 6),
        InterestBurden: ParseDecimal(r.InterestBurdenTTM, 18, 6),

        // Capital
        WorkingCapital: ParseDecimal(r.WorkingCapitalTTM),
        InvestedCapital: ParseDecimal(r.InvestedCapitalTTM),

        // Returns
        ReturnOnAssets: ParseDecimal(r.ReturnOnAssetsTTM, 18, 6),
        OperatingReturnOnAssets: ParseDecimal(r.OperatingReturnOnAssetsTTM, 18, 6),
        ReturnOnTangibleAssets: ParseDecimal(r.ReturnOnTangibleAssetsTTM, 18, 6),
        ReturnOnEquity: ParseDecimal(r.ReturnOnEquityTTM, 18, 6),
        ReturnOnInvestedCapital: ParseDecimal(r.ReturnOnInvestedCapitalTTM, 18, 6),
        ReturnOnCapitalEmployed: ParseDecimal(r.ReturnOnCapitalEmployedTTM, 18, 6),

        // Yields
        EarningsYield: ParseDecimal(r.EarningsYieldTTM, 18, 6),
        FreeCashFlowYield: ParseDecimal(r.FreeCashFlowYieldTTM, 18, 6),

        // Capex ratios
        CapexToOperatingCashFlow: ParseDecimal(r.CapexToOperatingCashFlowTTM, 18, 6),
        CapexToDepreciation: ParseDecimal(r.CapexToDepreciationTTM, 18, 6),
        CapexToRevenue: ParseDecimal(r.CapexToRevenueTTM, 18, 6),

        // Revenue ratios
        SgaToRevenue: ParseDecimal(r.SalesGeneralAndAdministrativeToRevenueTTM, 18, 6),
        RndToRevenue: ParseDecimal(r.ResearchAndDevelopementToRevenueTTM, 18, 6),
        StockBasedCompensationToRevenue: ParseDecimal(r.StockBasedCompensationToRevenueTTM, 18, 6),
        IntangiblesToTotalAssets: ParseDecimal(r.IntangiblesToTotalAssetsTTM, 18, 6),

        // Averages
        AverageReceivables: ParseDecimal(r.AverageReceivablesTTM),
        AveragePayables: ParseDecimal(r.AveragePayablesTTM),
        AverageInventory: ParseDecimal(r.AverageInventoryTTM),

        // Efficiency / turnover
        DaysOfSalesOutstanding: ParseDecimal(r.DaysOfSalesOutstandingTTM, 18, 6),
        DaysOfPayablesOutstanding: ParseDecimal(r.DaysOfPayablesOutstandingTTM, 18, 6),
        DaysOfInventoryOutstanding: ParseDecimal(r.DaysOfInventoryOutstandingTTM, 18, 6),
        OperatingCycle: ParseDecimal(r.OperatingCycleTTM, 18, 6),
        CashConversionCycle: ParseDecimal(r.CashConversionCycleTTM, 18, 6),

        // Cash flow
        FreeCashFlowToEquity: ParseDecimal(r.FreeCashFlowToEquityTTM),
        FreeCashFlowToFirm: ParseDecimal(r.FreeCashFlowToFirmTTM),

        // Asset values
        TangibleAssetValue: ParseDecimal(r.TangibleAssetValueTTM),
        NetCurrentAssetValue: ParseDecimal(r.NetCurrentAssetValueTTM)
    );
}

// Internal DTO — only used here, matches exact FMP JSON field names
internal class FmpStockQuoteResponseDto
{
    public string Symbol { get; set; } = string.Empty;
    public string? Price { get; set; }
    public string? Change { get; set; }
    public string? ChangePercentage { get; set; }
    public string? MarketCap { get; set; }
    // 52-week range as a single "low-high" string, e.g. "169.21-277.32"
    public string? Range { get; set; }
}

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

internal class FmpBalanceSheetResponseDto
{
    public string Date { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public string? ReportedCurrency { get; set; }
    public string? Cik { get; set; }
    public string? FilingDate { get; set; }
    public string? AcceptedDate { get; set; }
    public string? FiscalYear { get; set; }
    public string? Period { get; set; }
    public string? CashAndCashEquivalents { get; set; }
    public string? ShortTermInvestments { get; set; }
    public string? CashAndShortTermInvestments { get; set; }
    public string? NetReceivables { get; set; }
    public string? AccountsReceivables { get; set; }
    public string? OtherReceivables { get; set; }
    public string? Inventory { get; set; }
    public string? Prepaids { get; set; }
    public string? OtherCurrentAssets { get; set; }
    public string? TotalCurrentAssets { get; set; }
    public string? PropertyPlantEquipmentNet { get; set; }
    public string? Goodwill { get; set; }
    public string? IntangibleAssets { get; set; }
    public string? GoodwillAndIntangibleAssets { get; set; }
    public string? LongTermInvestments { get; set; }
    public string? TaxAssets { get; set; }
    public string? OtherNonCurrentAssets { get; set; }
    public string? TotalNonCurrentAssets { get; set; }
    public string? OtherAssets { get; set; }
    public string? TotalAssets { get; set; }
    public string? TotalPayables { get; set; }
    public string? AccountPayables { get; set; }
    public string? OtherPayables { get; set; }
    public string? AccruedExpenses { get; set; }
    public string? ShortTermDebt { get; set; }
    public string? CapitalLeaseObligationsCurrent { get; set; }
    public string? TaxPayables { get; set; }
    public string? DeferredRevenue { get; set; }
    public string? OtherCurrentLiabilities { get; set; }
    public string? TotalCurrentLiabilities { get; set; }
    public string? LongTermDebt { get; set; }
    public string? CapitalLeaseObligationsNonCurrent { get; set; }
    public string? DeferredRevenueNonCurrent { get; set; }
    public string? DeferredTaxLiabilitiesNonCurrent { get; set; }
    public string? OtherNonCurrentLiabilities { get; set; }
    public string? TotalNonCurrentLiabilities { get; set; }
    public string? OtherLiabilities { get; set; }
    public string? CapitalLeaseObligations { get; set; }
    public string? TotalLiabilities { get; set; }
    public string? TreasuryStock { get; set; }
    public string? PreferredStock { get; set; }
    public string? CommonStock { get; set; }
    public string? RetainedEarnings { get; set; }
    public string? AdditionalPaidInCapital { get; set; }
    public string? AccumulatedOtherComprehensiveIncomeLoss { get; set; }
    public string? OtherTotalStockholdersEquity { get; set; }
    public string? TotalStockholdersEquity { get; set; }
    public string? TotalEquity { get; set; }
    public string? MinorityInterest { get; set; }
    public string? TotalLiabilitiesAndTotalEquity { get; set; }
    public string? TotalInvestments { get; set; }
    public string? TotalDebt { get; set; }
    public string? NetDebt { get; set; }
}

internal class FmpCashFlowStatementResponseDto
{
    public string Date { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public string? ReportedCurrency { get; set; }
    public string? Cik { get; set; }
    public string? FilingDate { get; set; }
    public string? AcceptedDate { get; set; }
    public string? FiscalYear { get; set; }
    public string? Period { get; set; }
    public string? NetIncome { get; set; }
    public string? DepreciationAndAmortization { get; set; }
    public string? DeferredIncomeTax { get; set; }
    public string? StockBasedCompensation { get; set; }
    public string? ChangeInWorkingCapital { get; set; }
    public string? AccountsReceivables { get; set; }
    public string? Inventory { get; set; }
    public string? AccountsPayables { get; set; }
    public string? OtherWorkingCapital { get; set; }
    public string? OtherNonCashItems { get; set; }
    public string? NetCashProvidedByOperatingActivities { get; set; }
    public string? InvestmentsInPropertyPlantAndEquipment { get; set; }
    public string? AcquisitionsNet { get; set; }
    public string? PurchasesOfInvestments { get; set; }
    public string? SalesMaturitiesOfInvestments { get; set; }
    public string? OtherInvestingActivities { get; set; }
    public string? NetCashProvidedByInvestingActivities { get; set; }
    public string? NetDebtIssuance { get; set; }
    public string? LongTermNetDebtIssuance { get; set; }
    public string? ShortTermNetDebtIssuance { get; set; }
    public string? NetStockIssuance { get; set; }
    public string? NetCommonStockIssuance { get; set; }
    public string? CommonStockIssuance { get; set; }
    public string? CommonStockRepurchased { get; set; }
    public string? NetPreferredStockIssuance { get; set; }
    public string? NetDividendsPaid { get; set; }
    public string? CommonDividendsPaid { get; set; }
    public string? PreferredDividendsPaid { get; set; }
    public string? OtherFinancingActivities { get; set; }
    public string? NetCashProvidedByFinancingActivities { get; set; }
    public string? EffectOfForexChangesOnCash { get; set; }
    public string? NetChangeInCash { get; set; }
    public string? CashAtEndOfPeriod { get; set; }
    public string? CashAtBeginningOfPeriod { get; set; }
    public string? OperatingCashFlow { get; set; }
    public string? CapitalExpenditure { get; set; }
    public string? FreeCashFlow { get; set; }
    public string? IncomeTaxesPaid { get; set; }
    public string? InterestPaid { get; set; }
}

internal class FmpKeyMetricsTtmResponseDto
{
    public string Symbol { get; set; } = string.Empty;

    // Enterprise value & multiples
    public string? MarketCap { get; set; }
    public string? EnterpriseValueTTM { get; set; }
    public string? EvToSalesTTM { get; set; }
    public string? EvToOperatingCashFlowTTM { get; set; }
    public string? EvToFreeCashFlowTTM { get; set; }
    public string? EvToEBITDATTM { get; set; }
    public string? NetDebtToEBITDATTM { get; set; }

    // Liquidity
    public string? CurrentRatioTTM { get; set; }

    // Quality
    public string? IncomeQualityTTM { get; set; }

    // Graham
    public string? GrahamNumberTTM { get; set; }
    public string? GrahamNetNetTTM { get; set; }

    // Tax & interest burden
    public string? TaxBurdenTTM { get; set; }
    public string? InterestBurdenTTM { get; set; }

    // Capital
    public string? WorkingCapitalTTM { get; set; }
    public string? InvestedCapitalTTM { get; set; }

    // Returns
    public string? ReturnOnAssetsTTM { get; set; }
    public string? OperatingReturnOnAssetsTTM { get; set; }
    public string? ReturnOnTangibleAssetsTTM { get; set; }
    public string? ReturnOnEquityTTM { get; set; }
    public string? ReturnOnInvestedCapitalTTM { get; set; }
    public string? ReturnOnCapitalEmployedTTM { get; set; }

    // Yields
    public string? EarningsYieldTTM { get; set; }
    public string? FreeCashFlowYieldTTM { get; set; }

    // Capex ratios
    public string? CapexToOperatingCashFlowTTM { get; set; }
    public string? CapexToDepreciationTTM { get; set; }
    public string? CapexToRevenueTTM { get; set; }

    // Revenue ratios
    public string? SalesGeneralAndAdministrativeToRevenueTTM { get; set; }
    public string? ResearchAndDevelopementToRevenueTTM { get; set; }
    public string? StockBasedCompensationToRevenueTTM { get; set; }
    public string? IntangiblesToTotalAssetsTTM { get; set; }

    // Averages
    public string? AverageReceivablesTTM { get; set; }
    public string? AveragePayablesTTM { get; set; }
    public string? AverageInventoryTTM { get; set; }

    // Efficiency / turnover
    public string? DaysOfSalesOutstandingTTM { get; set; }
    public string? DaysOfPayablesOutstandingTTM { get; set; }
    public string? DaysOfInventoryOutstandingTTM { get; set; }
    public string? OperatingCycleTTM { get; set; }
    public string? CashConversionCycleTTM { get; set; }

    // Cash flow
    public string? FreeCashFlowToEquityTTM { get; set; }
    public string? FreeCashFlowToFirmTTM { get; set; }

    // Asset values
    public string? TangibleAssetValueTTM { get; set; }
    public string? NetCurrentAssetValueTTM { get; set; }
}

internal class FmpRatiosTtmResponseDto
{
    public string Symbol { get; set; } = string.Empty;

    // Profitability margins
    public string? GrossProfitMarginTTM { get; set; }
    public string? EbitMarginTTM { get; set; }
    public string? EbitdaMarginTTM { get; set; }
    public string? OperatingProfitMarginTTM { get; set; }
    public string? PretaxProfitMarginTTM { get; set; }
    public string? ContinuousOperationsProfitMarginTTM { get; set; }
    public string? NetProfitMarginTTM { get; set; }
    public string? BottomLineProfitMarginTTM { get; set; }

    // Efficiency / turnover
    public string? ReceivablesTurnoverTTM { get; set; }
    public string? PayablesTurnoverTTM { get; set; }
    public string? InventoryTurnoverTTM { get; set; }
    public string? FixedAssetTurnoverTTM { get; set; }
    public string? AssetTurnoverTTM { get; set; }

    // Liquidity
    public string? CurrentRatioTTM { get; set; }
    public string? QuickRatioTTM { get; set; }
    public string? SolvencyRatioTTM { get; set; }
    public string? CashRatioTTM { get; set; }

    // Valuation
    public string? PriceToEarningsRatioTTM { get; set; }
    public string? PriceToEarningsGrowthRatioTTM { get; set; }
    public string? ForwardPriceToEarningsGrowthRatioTTM { get; set; }
    public string? PriceToBookRatioTTM { get; set; }
    public string? PriceToSalesRatioTTM { get; set; }
    public string? PriceToFreeCashFlowRatioTTM { get; set; }
    public string? PriceToOperatingCashFlowRatioTTM { get; set; }

    // Leverage
    public string? DebtToAssetsRatioTTM { get; set; }
    public string? DebtToEquityRatioTTM { get; set; }
    public string? DebtToCapitalRatioTTM { get; set; }
    public string? LongTermDebtToCapitalRatioTTM { get; set; }
    public string? FinancialLeverageRatioTTM { get; set; }

    // Cash flow
    public string? WorkingCapitalTurnoverRatioTTM { get; set; }
    public string? OperatingCashFlowRatioTTM { get; set; }
    public string? OperatingCashFlowSalesRatioTTM { get; set; }
    public string? FreeCashFlowOperatingCashFlowRatioTTM { get; set; }
    public string? DebtServiceCoverageRatioTTM { get; set; }
    public string? InterestCoverageRatioTTM { get; set; }
    public string? ShortTermOperatingCashFlowCoverageRatioTTM { get; set; }
    public string? OperatingCashFlowCoverageRatioTTM { get; set; }
    public string? CapitalExpenditureCoverageRatioTTM { get; set; }

    // Dividend
    public string? DividendPaidAndCapexCoverageRatioTTM { get; set; }
    public string? DividendPayoutRatioTTM { get; set; }
    public string? DividendYieldTTM { get; set; }
    public string? DividendPerShareTTM { get; set; }

    // Per-share metrics
    public string? EnterpriseValueTTM { get; set; }
    public string? RevenuePerShareTTM { get; set; }
    public string? NetIncomePerShareTTM { get; set; }
    public string? InterestDebtPerShareTTM { get; set; }
    public string? CashPerShareTTM { get; set; }
    public string? BookValuePerShareTTM { get; set; }
    public string? TangibleBookValuePerShareTTM { get; set; }
    public string? ShareholdersEquityPerShareTTM { get; set; }
    public string? OperatingCashFlowPerShareTTM { get; set; }
    public string? CapexPerShareTTM { get; set; }
    public string? FreeCashFlowPerShareTTM { get; set; }

    // Other
    public string? NetIncomePerEBTTTM { get; set; }
    public string? EbtPerEbitTTM { get; set; }
    public string? PriceToFairValueTTM { get; set; }
    public string? DebtToMarketCapTTM { get; set; }
    public string? EffectiveTaxRateTTM { get; set; }
    public string? EnterpriseValueMultipleTTM { get; set; }
}

internal class FmpStockNewsResponseDto
{
    public string? Symbol { get; set; }
    public string? PublishedDate { get; set; }
    public string? Publisher { get; set; }
    public string? Title { get; set; }
    public string? Image { get; set; }
    public string? Site { get; set; }
    public string? Text { get; set; }
    public string? Url { get; set; }
}

internal class FmpInsiderTradeResponseDto
{
    public string? Symbol { get; set; }
    public string? FilingDate { get; set; }
    public string? TransactionDate { get; set; }
    public string? ReportingCik { get; set; }
    public string? CompanyCik { get; set; }
    public string? TransactionType { get; set; }
    public decimal? SecuritiesOwned { get; set; }
    public string? ReportingName { get; set; }
    public string? TypeOfOwner { get; set; }
    public string? AcquisitionOrDisposition { get; set; }
    public string? DirectOrIndirect { get; set; }
    public string? FormType { get; set; }
    public decimal? SecuritiesTransacted { get; set; }
    public decimal? Price { get; set; }
    public string? SecurityName { get; set; }
    public string? Url { get; set; }
}

internal class FmpRevenueSegmentationResponseDto
{
    public string Symbol { get; set; } = string.Empty;
    public int FiscalYear { get; set; }
    public string Period { get; set; } = string.Empty;
    public string? ReportedCurrency { get; set; }
    public string Date { get; set; } = string.Empty;
    public Dictionary<string, decimal>? Data { get; set; }
}

internal class FmpAnalystEstimateResponseDto
{
    public string? Symbol { get; set; }
    public string Date { get; set; } = string.Empty;
    public decimal? RevenueLow { get; set; }
    public decimal? RevenueHigh { get; set; }
    public decimal? RevenueAvg { get; set; }
    public decimal? EbitdaLow { get; set; }
    public decimal? EbitdaHigh { get; set; }
    public decimal? EbitdaAvg { get; set; }
    public decimal? EbitLow { get; set; }
    public decimal? EbitHigh { get; set; }
    public decimal? EbitAvg { get; set; }
    public decimal? NetIncomeLow { get; set; }
    public decimal? NetIncomeHigh { get; set; }
    public decimal? NetIncomeAvg { get; set; }
    public decimal? SgaExpenseLow { get; set; }
    public decimal? SgaExpenseHigh { get; set; }
    public decimal? SgaExpenseAvg { get; set; }
    public decimal? EpsAvg { get; set; }
    public decimal? EpsHigh { get; set; }
    public decimal? EpsLow { get; set; }
    public int? NumAnalystsRevenue { get; set; }
    public int? NumAnalystsEps { get; set; }
}

internal class FmpHistoricalPriceEodResponseDto
{
    public string Date { get; set; } = string.Empty;
    public decimal? Price { get; set; }
    public long? Volume { get; set; }
}

internal class FmpGradesConsensusResponseDto
{
    public string? Symbol { get; set; }
    public int? StrongBuy { get; set; }
    public int? Buy { get; set; }
    public int? Hold { get; set; }
    public int? Sell { get; set; }
    public int? StrongSell { get; set; }
    public string? Consensus { get; set; }
}

internal class FmpPriceTargetConsensusResponseDto
{
    public string? Symbol { get; set; }
    public decimal? TargetHigh { get; set; }
    public decimal? TargetLow { get; set; }
    public decimal? TargetConsensus { get; set; }
    public decimal? TargetMedian { get; set; }
}

internal class FmpKeyMetricsResponseDto
{
    public string? Symbol { get; set; }
    public string? Date { get; set; }
    public string? FiscalYear { get; set; }
    public string? Period { get; set; }
    public string? ReportedCurrency { get; set; }
    public decimal? MarketCap { get; set; }
    public decimal? EnterpriseValue { get; set; }
    public decimal? EvToSales { get; set; }
    public decimal? EvToOperatingCashFlow { get; set; }
    public decimal? EvToFreeCashFlow { get; set; }
    public decimal? EvToEBITDA { get; set; }
    public decimal? NetDebtToEBITDA { get; set; }
    public decimal? CurrentRatio { get; set; }
    public decimal? IncomeQuality { get; set; }
    public decimal? GrahamNumber { get; set; }
    public decimal? GrahamNetNet { get; set; }
    public decimal? TaxBurden { get; set; }
    public decimal? InterestBurden { get; set; }
    public decimal? WorkingCapital { get; set; }
    public decimal? InvestedCapital { get; set; }
    public decimal? ReturnOnAssets { get; set; }
    public decimal? OperatingReturnOnAssets { get; set; }
    public decimal? ReturnOnTangibleAssets { get; set; }
    public decimal? ReturnOnEquity { get; set; }
    public decimal? ReturnOnInvestedCapital { get; set; }
    public decimal? ReturnOnCapitalEmployed { get; set; }
    public decimal? EarningsYield { get; set; }
    public decimal? FreeCashFlowYield { get; set; }
    public decimal? CapexToOperatingCashFlow { get; set; }
    public decimal? CapexToDepreciation { get; set; }
    public decimal? CapexToRevenue { get; set; }
    public decimal? SalesGeneralAndAdministrativeToRevenue { get; set; }
    public decimal? ResearchAndDevelopementToRevenue { get; set; }
    public decimal? StockBasedCompensationToRevenue { get; set; }
    public decimal? IntangiblesToTotalAssets { get; set; }
    public decimal? AverageReceivables { get; set; }
    public decimal? AveragePayables { get; set; }
    public decimal? AverageInventory { get; set; }
    public decimal? DaysOfSalesOutstanding { get; set; }
    public decimal? DaysOfPayablesOutstanding { get; set; }
    public decimal? DaysOfInventoryOutstanding { get; set; }
    public decimal? OperatingCycle { get; set; }
    public decimal? CashConversionCycle { get; set; }
    public decimal? FreeCashFlowToEquity { get; set; }
    public decimal? FreeCashFlowToFirm { get; set; }
    public decimal? TangibleAssetValue { get; set; }
    public decimal? NetCurrentAssetValue { get; set; }
}

internal class FmpRatiosResponseDto
{
    public string? Symbol { get; set; }
    public string? Date { get; set; }
    public string? FiscalYear { get; set; }
    public string? Period { get; set; }
    public string? ReportedCurrency { get; set; }
    public decimal? GrossProfitMargin { get; set; }
    public decimal? EbitMargin { get; set; }
    public decimal? EbitdaMargin { get; set; }
    public decimal? OperatingProfitMargin { get; set; }
    public decimal? PretaxProfitMargin { get; set; }
    public decimal? ContinuousOperationsProfitMargin { get; set; }
    public decimal? NetProfitMargin { get; set; }
    public decimal? BottomLineProfitMargin { get; set; }
    public decimal? ReceivablesTurnover { get; set; }
    public decimal? PayablesTurnover { get; set; }
    public decimal? InventoryTurnover { get; set; }
    public decimal? FixedAssetTurnover { get; set; }
    public decimal? AssetTurnover { get; set; }
    public decimal? CurrentRatio { get; set; }
    public decimal? QuickRatio { get; set; }
    public decimal? SolvencyRatio { get; set; }
    public decimal? CashRatio { get; set; }
    public decimal? PriceToEarningsRatio { get; set; }
    public decimal? PriceToEarningsGrowthRatio { get; set; }
    public decimal? ForwardPriceToEarningsGrowthRatio { get; set; }
    public decimal? PriceToBookRatio { get; set; }
    public decimal? PriceToSalesRatio { get; set; }
    public decimal? PriceToFreeCashFlowRatio { get; set; }
    public decimal? PriceToOperatingCashFlowRatio { get; set; }
    public decimal? DebtToAssetsRatio { get; set; }
    public decimal? DebtToEquityRatio { get; set; }
    public decimal? DebtToCapitalRatio { get; set; }
    public decimal? LongTermDebtToCapitalRatio { get; set; }
    public decimal? FinancialLeverageRatio { get; set; }
    public decimal? WorkingCapitalTurnoverRatio { get; set; }
    public decimal? OperatingCashFlowRatio { get; set; }
    public decimal? OperatingCashFlowSalesRatio { get; set; }
    public decimal? FreeCashFlowOperatingCashFlowRatio { get; set; }
    public decimal? DebtServiceCoverageRatio { get; set; }
    public decimal? InterestCoverageRatio { get; set; }
    public decimal? ShortTermOperatingCashFlowCoverageRatio { get; set; }
    public decimal? OperatingCashFlowCoverageRatio { get; set; }
    public decimal? CapitalExpenditureCoverageRatio { get; set; }
    public decimal? DividendPaidAndCapexCoverageRatio { get; set; }
    public decimal? DividendPayoutRatio { get; set; }
    public decimal? DividendYield { get; set; }
    public decimal? DividendYieldPercentage { get; set; }
    public decimal? RevenuePerShare { get; set; }
    public decimal? NetIncomePerShare { get; set; }
    public decimal? InterestDebtPerShare { get; set; }
    public decimal? CashPerShare { get; set; }
    public decimal? BookValuePerShare { get; set; }
    public decimal? TangibleBookValuePerShare { get; set; }
    public decimal? ShareholdersEquityPerShare { get; set; }
    public decimal? OperatingCashFlowPerShare { get; set; }
    public decimal? CapexPerShare { get; set; }
    public decimal? FreeCashFlowPerShare { get; set; }
    public decimal? NetIncomePerEBT { get; set; }
    public decimal? EbtPerEbit { get; set; }
    public decimal? PriceToFairValue { get; set; }
    public decimal? DebtToMarketCap { get; set; }
    public decimal? EffectiveTaxRate { get; set; }
    public decimal? EnterpriseValueMultiple { get; set; }
}

internal class FmpEarningsCalendarResponseDto
{
    public string? Symbol { get; set; }
    public string? Date { get; set; }
    public decimal? EpsActual { get; set; }
    public decimal? EpsEstimated { get; set; }
    public decimal? RevenueActual { get; set; }
    public decimal? RevenueEstimated { get; set; }
    public string? Time { get; set; }
    public string? LastUpdated { get; set; }
}

internal class FmpInstitutional13FDatesResponseDto
{
    public int Year { get; set; }
    public int Quarter { get; set; }
    public string? Date { get; set; }
}

internal class FmpStockInstitutionalHolderResponseDto
{
    public string? Cik { get; set; }
    public string? InvestorName { get; set; }
    // Same "securityCusip"/"sharesNumber"/"marketValue" naming family as portfolio-holdings.
    public string? SecurityCusip { get; set; }
    public string? PutCallShare { get; set; }
    public decimal? SharesNumber { get; set; }
    public decimal? ChangeInSharesNumber { get; set; }
    public decimal? MarketValue { get; set; }
    public decimal? Weight { get; set; }
    public decimal? ChangeInWeight { get; set; }
    public bool? IsNew { get; set; }
    public bool? IsSoldOut { get; set; }
    public decimal? Ownership { get; set; }
    public decimal? AvgPricePaid { get; set; }
    public decimal? QuarterEndPrice { get; set; }
}

internal class FmpStockPositionsSummaryResponseDto
{
    public string? Symbol { get; set; }
    public int? InvestorsHolding { get; set; }
    public int? InvestorsHoldingChange { get; set; }
    // FMP spells it "numberOf13Fshares" (lowercase s in "shares").
    public decimal? NumberOf13Fshares { get; set; }
    public decimal? TotalInvested { get; set; }
    public decimal? OwnershipPercent { get; set; }
    public int? NewPositions { get; set; }
    public int? IncreasedPositions { get; set; }
    public int? ClosedPositions { get; set; }
    public int? ReducedPositions { get; set; }
    public decimal? TotalCalls { get; set; }
    public decimal? TotalPuts { get; set; }
    public decimal? PutCallRatio { get; set; }
}

internal class FmpInstitutional13FLatestFilingResponseDto
{
    public string? Cik { get; set; }
    public string? Name { get; set; }
    public string? Date { get; set; }          // period of report (quarter end), "2025-12-31"
    public string? FilingDate { get; set; }    // "2026-01-08 00:00:00"
    public string? AcceptedDate { get; set; }  // "2026-01-08 15:23:04"
    public string? FormType { get; set; }      // "13F-HR" | "13F-HR/A"
}

internal class FmpInstitutional13FPerformanceResponseDto
{
    public string? Date { get; set; }
    // FMP uses confusing names: portfolioSize is actually the count of positions.
    // The dollar value lives in marketValue.
    public int? PortfolioSize { get; set; }
    // FMP sometimes returns marketValue as a DECIMAL (e.g. 2660565.18 on older/small
    // quarters). A `long?` deserialization throws on the fractional part and — as with the
    // overflow fields below — one bad row nukes the whole performance object. Parse as double.
    public double? MarketValue { get; set; }
    // These arrive as JSON numbers that FMP occasionally returns as garbage magnitudes
    // (e.g. performanceSinceInceptionPercentage = 6.24E+30). That overflows `decimal` at
    // DESERIALIZATION time and throws before any clamp runs — nuking the whole row (incl.
    // valid AUM/1Y/3Y). Parse as `double` (holds E+30) and clamp/null via ClampDoubleNullable.
    public double? AverageHoldingPeriod { get; set; }
    public double? Turnover { get; set; }
    // The percentage versions of performance (the absolute USD versions exist on FMP but we don't store them).
    // performancePercentage (no suffix) is THIS quarter's return; performanceRelativeToSP500Percentage its SPY-relative twin.
    public double? PerformancePercentage { get; set; }
    public double? PerformanceRelativeToSP500Percentage { get; set; }
    public double? PerformancePercentage1year { get; set; }
    public double? PerformancePercentage3year { get; set; }
    public double? PerformancePercentage5year { get; set; }
    public double? PerformanceSinceInceptionPercentage { get; set; }
    // FMP's actual field naming order is "performance{N}yearRelativeToSP500Percentage".
    public double? Performance1yearRelativeToSP500Percentage { get; set; }
    public double? Performance3yearRelativeToSP500Percentage { get; set; }
    public double? Performance5yearRelativeToSP500Percentage { get; set; }
    public double? PerformanceSinceInceptionRelativeToSP500Percentage { get; set; }
}

internal class FmpInstitutional13FSectorResponseDto
{
    public string? IndustryTitle { get; set; }
    public decimal? Weight { get; set; }
    public decimal? LastWeight { get; set; }
    public decimal? ChangeInWeight { get; set; }
    public decimal? Performance { get; set; }
}

internal class FmpInstitutionalOwnershipListResponseDto
{
    public string? Cik { get; set; }
    public string? Name { get; set; }
}

internal class FmpInstitutional13FPortfolioHoldingsResponseDto
{
    public string? Date { get; set; }
    public string? Cik { get; set; }
    public string? FilingDate { get; set; }
    public string? Symbol { get; set; }
    public string? SecurityName { get; set; }
    public string? SecurityCusip { get; set; }
    public string? PutCallShare { get; set; }
    public decimal? SharesNumber { get; set; }
    public decimal? LastSharesNumber { get; set; }
    public decimal? ChangeInSharesNumber { get; set; }
    public decimal? MarketValue { get; set; }
    public decimal? LastMarketValue { get; set; }
    public decimal? ChangeInMarketValue { get; set; }
    public decimal? Weight { get; set; }
    public decimal? LastWeight { get; set; }
    public decimal? ChangeInWeight { get; set; }
    public bool? IsNew { get; set; }
    public bool? IsSoldOut { get; set; }
    public string? FirstAdded { get; set; }
    public int? HoldingPeriod { get; set; }
    public decimal? Ownership { get; set; }
    public decimal? ChangeInOwnership { get; set; }
    public decimal? AvgPricePaid { get; set; }
    public string? IndustryTitle { get; set; }
    public decimal? QuarterEndPrice { get; set; }
}

internal class FmpSymbolChangeResponseDto
{
    public string? Date { get; set; }
    // /stable/symbol-change names this `companyName` (v4 used `name`).
    public string? CompanyName { get; set; }
    public string? OldSymbol { get; set; }
    public string? NewSymbol { get; set; }
}
