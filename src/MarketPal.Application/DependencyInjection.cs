using Gridify;
using MarketPal.Application.Ai;
using MarketPal.Application.Common;
using MarketPal.Application.Dashboard;
using MarketPal.Application.Investors.Mappers;
using MarketPal.Domain.Investors;
using Microsoft.Extensions.DependencyInjection;

namespace MarketPal.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        services.AddScoped<PatreonEntitlementSyncer>();
        services.AddScoped<Alerts.IAlertLimitService, Alerts.AlertLimitService>();
        services.AddScoped<IDashboardSourceResolver, DashboardSourceResolver>();
        services.AddScoped<ISummaryLocalizer, SummaryLocalizer>();
        services.AddScoped<IEarningsSummaryGenerator, EarningsSummaryGenerator>();
        services.AddScoped<IInsiderSummaryGenerator, InsiderSummaryGenerator>();
        services.AddScoped<SymbolChangeResolver>();
        services.AddScoped<InvestorSlugResolver>();

        services.AddSingleton<IGridifyMapper<Filer>, FilerListGridifyMapper>();
        services.AddSingleton<IGridifyMapper<FilerHolding>, FilerHoldingGridifyMapper>();

        return services;
    }
}
