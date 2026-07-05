using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace MarketPal.Api.Conventions;

/// <summary>
/// Removes controllers marked [DevelopmentOnly] from the MVC application model unless the app is
/// running in the Development environment — so test/diagnostic endpoints are not mapped (and cannot
/// be reached) in any other environment.
/// </summary>
public class DevelopmentOnlyControllerConvention(bool isDevelopment) : IApplicationModelConvention
{
    public void Apply(ApplicationModel application)
    {
        if (isDevelopment) return;

        var devOnly = application.Controllers
            .Where(c => c.Attributes.OfType<DevelopmentOnlyAttribute>().Any())
            .ToList();

        foreach (var controller in devOnly)
            application.Controllers.Remove(controller);
    }
}
