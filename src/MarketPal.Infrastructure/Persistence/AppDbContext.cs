using MarketPal.Domain.Ai;
using MarketPal.Domain.Alerts;
using MarketPal.Domain.Auth;
using MarketPal.Domain.Billing;
using MarketPal.Domain.Dashboard;
using MarketPal.Domain.Financials;
using MarketPal.Domain.Investors;
using MarketPal.Domain.Market;
using MarketPal.Domain.News;
using MarketPal.Domain.Portfolio;
using MarketPal.Domain.Reports;
using MarketPal.Domain.Usage;
using MarketPal.Domain.Watchlist;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Auth schema
    public DbSet<User> Users => Set<User>();

    // Market schema
    public DbSet<Stock> Stocks => Set<Stock>();
    public DbSet<StockQuote> StockQuotes => Set<StockQuote>();
    public DbSet<CompanyProfile> CompanyProfiles => Set<CompanyProfile>();
    public DbSet<StockImportState> StockImportStates => Set<StockImportState>();
    public DbSet<HistoricalPrice> HistoricalPrices => Set<HistoricalPrice>();
    public DbSet<SymbolChange> SymbolChanges => Set<SymbolChange>();

    // Financials schema
    public DbSet<IncomeStatement> IncomeStatements => Set<IncomeStatement>();
    public DbSet<BalanceSheet> BalanceSheets => Set<BalanceSheet>();
    public DbSet<CashFlowStatement> CashFlowStatements => Set<CashFlowStatement>();
    public DbSet<KeyMetricsTtm> KeyMetricsTtm => Set<KeyMetricsTtm>();
    public DbSet<KeyMetrics> KeyMetrics => Set<KeyMetrics>();
    public DbSet<RatiosTtm> RatiosTtm => Set<RatiosTtm>();
    public DbSet<Ratios> Ratios => Set<Ratios>();
    public DbSet<RevenueProductSegmentation> RevenueProductSegmentations => Set<RevenueProductSegmentation>();
    public DbSet<RevenueGeographicSegmentation> RevenueGeographicSegmentations => Set<RevenueGeographicSegmentation>();
    public DbSet<InsiderTrade> InsiderTrades => Set<InsiderTrade>();
    public DbSet<AnalystEstimate> AnalystEstimates => Set<AnalystEstimate>();
    public DbSet<EarningsCalendar> EarningsCalendars => Set<EarningsCalendar>();

    // News schema
    public DbSet<StockNews> StockNews => Set<StockNews>();
    public DbSet<PressRelease> PressReleases => Set<PressRelease>();

    // Watchlist schema
    public DbSet<Domain.Watchlist.Watchlist> Watchlists => Set<Domain.Watchlist.Watchlist>();
    public DbSet<WatchlistStock> WatchlistStocks => Set<WatchlistStock>();

    // Investors schema
    public DbSet<Filer> Filers => Set<Filer>();
    public DbSet<Person> Persons => Set<Person>();
    public DbSet<FilerHolding> FilerHoldings => Set<FilerHolding>();
    public DbSet<FilerSector> FilerSectors => Set<FilerSector>();
    public DbSet<FilerPerformance> FilerPerformances => Set<FilerPerformance>();
    public DbSet<FilerPerformancePoint> FilerPerformancePoints => Set<FilerPerformancePoint>();
    public DbSet<FilerFiling> FilerFilings => Set<FilerFiling>();
    public DbSet<StockHolder> StockHolders => Set<StockHolder>();
    public DbSet<StockPositionsSummary> StockPositionsSummaries => Set<StockPositionsSummary>();

    // Portfolio schema
    public DbSet<PortfolioHolding> PortfolioHoldings => Set<PortfolioHolding>();

    // Ai schema
    public DbSet<AiSummary> AiSummaries => Set<AiSummary>();
    public DbSet<AiSummaryUnlock> AiSummaryUnlocks => Set<AiSummaryUnlock>();

    // Dashboard schema
    public DbSet<DashboardRead> DashboardReads => Set<DashboardRead>();

    // Reports schema
    public DbSet<Report> Reports => Set<Report>();

    // Usage schema
    public DbSet<UsageEvent> UsageEvents => Set<UsageEvent>();

    // Billing schema
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<StripeWebhookEvent> StripeWebhookEvents => Set<StripeWebhookEvent>();

    // Alerts schema
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<AlertFire> AlertFires => Set<AlertFire>();
    public DbSet<AlertWatermark> AlertWatermarks => Set<AlertWatermark>();
    public DbSet<AlertEvalState> AlertEvalStates => Set<AlertEvalState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}