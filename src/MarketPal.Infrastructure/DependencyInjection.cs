using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Settings;
using MarketPal.Infrastructure.Auth;
using MarketPal.Infrastructure.ExternalApis.Anthropic;
using MarketPal.Infrastructure.ExternalApis.Discord;
using MarketPal.Infrastructure.ExternalApis.FinancialModelingPrep;
using MarketPal.Infrastructure.ExternalApis.OpenAi;
using MarketPal.Infrastructure.ExternalApis.Stripe;
using MarketPal.Infrastructure.Persistence;
using MarketPal.Infrastructure.Persistence.Repositories;
using MarketPal.Infrastructure.Persistence.Repositories.Investors;
using MarketPal.Infrastructure.Persistence.Repositories.Notable;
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

        services.AddScoped<IUsageEventRepository, UsageEventRepository>();

        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
        services.AddScoped<IStripeWebhookEventRepository, StripeWebhookEventRepository>();

        services.AddScoped<INotableInvestorRepository, NotableInvestorRepository>();
        services.AddScoped<IInvestorPortfolioRepository, InvestorPortfolioRepository>();
        services.AddScoped<IInvestorSectorRepository, InvestorSectorRepository>();
        services.AddScoped<IInvestorPerformanceRepository, InvestorPerformanceRepository>();

        services.AddScoped<IFilerRepository, FilerRepository>();
        services.AddScoped<IPersonRepository, PersonRepository>();
        services.AddScoped<IFilerHoldingRepository, FilerHoldingRepository>();
        services.AddScoped<IFilerSectorRepository, FilerSectorRepository>();
        services.AddScoped<IFilerPerformanceRepository, FilerPerformanceRepository>();

        services.AddHttpClient<IFmpClient, FmpClient>(client =>
        {
            client.BaseAddress = new Uri(configuration["fmp:BaseUrl"]
                                         ?? "https://financialmodelingprep.com");
        });

        services.AddHttpClient<IDiscordAuthService, DiscordAuthService>(client =>
        {
            client.BaseAddress = new Uri(configuration["discord:BaseUrl"]
                                         ?? "https://discord.com");
        });

        services.AddSingleton<IJwtService, JwtService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITranslationService, OpenAiTranslationService>();
        services.AddSingleton<IAnthropicClient, AnthropicClientWrapper>();

        services.Configure<StripeOptions>(configuration.GetSection(StripeOptions.SectionName));
        services.AddSingleton<IStripeService, StripeService>();

        return services;
    }
}