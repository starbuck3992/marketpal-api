using MarketPal.Application.Common;
using MarketPal.Application.Dashboard;
using Microsoft.Extensions.DependencyInjection;

namespace MarketPal.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        services.AddScoped<PatreonEntitlementSyncer>();
        services.AddScoped<IDashboardSourceResolver, DashboardSourceResolver>();
        services.AddScoped<SymbolChangeResolver>();
        services.AddScoped<InvestorSlugResolver>();

        return services;
    }
}