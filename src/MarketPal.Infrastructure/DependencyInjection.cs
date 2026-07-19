using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Settings;
using MarketPal.Infrastructure.Auth;
using MarketPal.Infrastructure.ExternalApis.Anthropic;
using MarketPal.Infrastructure.ExternalApis.Discord;
using MarketPal.Infrastructure.ExternalApis.FinancialModelingPrep;
using MarketPal.Infrastructure.ExternalApis.Resend;
using MarketPal.Infrastructure.ExternalApis.Stripe;
using MarketPal.Infrastructure.ExternalApis.Wikipedia;
using MarketPal.Infrastructure.Persistence;
using MarketPal.Infrastructure.Persistence.Repositories;
using MarketPal.Infrastructure.Persistence.Repositories.Investors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MarketPal.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"),
                npgsqlOptions =>
                {
                    npgsqlOptions.CommandTimeout(120);
                    npgsqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(10),
                        errorCodesToAdd: null);
                }));

        services.AddScoped<IStockRepository, StockRepository>();
        services.AddScoped<IStockQuoteRepository, StockQuoteRepository>();
        services.AddScoped<ICompanyProfileRepository, CompanyProfileRepository>();
        services.AddScoped<IImportStateRepository, ImportStateRepository>();
        services.AddScoped<IHistoricalPriceRepository, HistoricalPriceRepository>();
        services.AddScoped<ISymbolChangeRepository, SymbolChangeRepository>();

        services.AddScoped<IIncomeStatementRepository, IncomeStatementRepository>();
        services.AddScoped<IBalanceSheetRepository, BalanceSheetRepository>();
        services.AddScoped<ICashFlowStatementRepository, CashFlowStatementRepository>();
        services.AddScoped<IKeyMetricsTtmRepository, KeyMetricsTtmRepository>();
        services.AddScoped<IKeyMetricsRepository, KeyMetricsRepository>();
        services.AddScoped<IRatiosTtmRepository, RatiosTtmRepository>();
        services.AddScoped<IRatiosRepository, RatiosRepository>();
        services.AddScoped<IRevenueProductSegmentationRepository, RevenueProductSegmentationRepository>();
        services.AddScoped<IRevenueGeographicSegmentationRepository, RevenueGeographicSegmentationRepository>();
        services.AddScoped<IInsiderTradeRepository, InsiderTradeRepository>();
        services.AddScoped<IAnalystEstimateRepository, AnalystEstimateRepository>();
        services.AddScoped<IEarningsCalendarRepository, EarningsCalendarRepository>();

        services.AddScoped<IStockNewsRepository, StockNewsRepository>();
        services.AddScoped<IPressReleaseRepository, PressReleaseRepository>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IWatchlistRepository, WatchlistRepository>();

        services.AddScoped<IPortfolioRepository, PortfolioRepository>();
        services.AddScoped<IAiSummaryRepository, AiSummaryRepository>();
        services.AddScoped<IDashboardReadRepository, DashboardReadRepository>();

        services.AddScoped<IReportRepository, ReportRepository>();

        services.AddScoped<IAlertRepository, AlertRepository>();
        services.AddScoped<IAlertFireRepository, AlertFireRepository>();
        services.AddScoped<IAlertWatermarkRepository, AlertWatermarkRepository>();
        services.AddScoped<IAlertEvalStateRepository, AlertEvalStateRepository>();
        services.AddScoped<IAlertSourceReader, AlertSourceReader>();

        services.AddScoped<IUsageEventRepository, UsageEventRepository>();

        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
        services.AddScoped<IStripeWebhookEventRepository, StripeWebhookEventRepository>();

        services.AddScoped<IFilerRepository, FilerRepository>();
        services.AddScoped<IPersonRepository, PersonRepository>();
        services.AddScoped<IFilerHoldingRepository, FilerHoldingRepository>();
        services.AddScoped<IFilerSectorRepository, FilerSectorRepository>();
        services.AddScoped<IFilerPerformanceRepository, FilerPerformanceRepository>();
        services.AddScoped<IFilerPerformancePointRepository, FilerPerformancePointRepository>();
        services.AddScoped<IFilerFilingRepository, FilerFilingRepository>();
        services.AddScoped<IStockHolderRepository, StockHolderRepository>();
        services.AddScoped<IStockPositionsSummaryRepository, StockPositionsSummaryRepository>();

        services.AddTransient<FmpLoggingHandler>();
        services.AddHttpClient<IFmpClient, FmpClient>(client =>
        {
            client.BaseAddress = new Uri(configuration["fmp:BaseUrl"]
                                         ?? "https://financialmodelingprep.com");
            // Fail fast when FMP throttles by stalling connections — the default
            // 100s would make every bulk-loop iteration hang for the full window.
            client.Timeout = TimeSpan.FromSeconds(30);
        }).AddHttpMessageHandler<FmpLoggingHandler>();

        services.AddHttpClient<IWikipediaClient, WikipediaClient>(client =>
        {
            client.BaseAddress = new Uri("https://en.wikipedia.org");
            // Wikipedia's API policy requires an identifying User-Agent.
            client.DefaultRequestHeaders.UserAgent.ParseAdd("MarketPal/1.0 (https://marketpal.io)");
        });

        services.AddHttpClient<IDiscordAuthService, DiscordAuthService>(client =>
        {
            client.BaseAddress = new Uri(configuration["discord:BaseUrl"]
                                         ?? "https://discord.com");
        });

        // Alert delivery senders (Card 3). Bot client is separate from the OAuth client above.
        services.AddHttpClient<IDiscordNotifier, DiscordBotNotifier>(client =>
        {
            client.BaseAddress = new Uri(configuration["discord:BaseUrl"]
                                         ?? "https://discord.com");
        });

        services.AddHttpClient<IEmailSender, ResendEmailSender>(client =>
        {
            client.BaseAddress = new Uri(configuration["Resend:BaseUrl"]
                                         ?? "https://api.resend.com");
        });

        services.AddSingleton<IJwtService, JwtService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITranslationService, AnthropicTranslationService>();
        services.AddSingleton<IAnthropicClient, AnthropicClientWrapper>();

        services.Configure<StripeOptions>(configuration.GetSection(StripeOptions.SectionName));
        services.AddSingleton<IStripeService, StripeService>();

        services.Configure<AlertOptions>(configuration.GetSection(AlertOptions.SectionName));

        return services;
    }
}