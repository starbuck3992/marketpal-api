using MarketPal.Domain.Common;
using MarketPal.Domain.Financials;
using MarketPal.Domain.News;

namespace MarketPal.Domain.Market;

public class Stock : BaseEntity
{
    public required string Ticker { get; set; }
    public required string Name { get; set; }
    public required string Exchange { get; set; }
    public required string ExchangeFullName { get; set; }
    public required string Currency { get; set; }
    public required string Sector { get; set; }
    public required string Industry { get; set; }
    public required string Country { get; set; }
    public string? Cik { get; set; }
    public string? Isin { get; set; }
    public string? Cusip { get; set; }
    public string? LogoUrl { get; set; }
    public bool IsEtf { get; set; }
    public bool IsAdr { get; set; }
    public bool IsFund { get; set; }

    /// <summary>
    /// Instrument kind. Equities/ETFs are Stock; benchmark indices (e.g. ^SP500TR) are Index
    /// and are excluded from equity-facing surfaces (search, portfolio/watchlist add).
    /// </summary>
    public AssetType AssetType { get; set; } = AssetType.Stock;

    public bool IsActive { get; set; } = true;
    public DateTime? LastRetrieval { get; set; }
    
    // Navigation properties — Market
    public StockQuote? Quote { get; set; }
    public CompanyProfile? Profile { get; set; }

    // Navigation properties — Financials
    public List<IncomeStatement> IncomeStatements { get; set; } = [];
    public List<BalanceSheet> BalanceSheets { get; set; } = [];
    public List<CashFlowStatement> CashFlowStatements { get; set; } = [];
    public List<RevenueProductSegmentation> RevenueProductSegmentations { get; set; } = [];
    public List<RevenueGeographicSegmentation> RevenueGeographicSegmentations { get; set; } = [];
    
    public KeyMetricsTtm? KeyMetricsTtm { get; set; }
    public List<KeyMetrics> KeyMetrics { get; set; } = [];
    public RatiosTtm? RatiosTtm { get; set; }
    public List<Ratios> Ratios { get; set; } = [];
    public List<InsiderTrade> InsiderTrades { get; set; } = [];
    public List<AnalystEstimate> AnalystEstimates { get; set; } = [];
    public List<EarningsCalendar> EarningsCalendars { get; set; } = [];

    // Navigation properties — News
    public List<StockNews> News { get; set; } = [];
    public List<PressRelease> PressReleases { get; set; } = [];
}