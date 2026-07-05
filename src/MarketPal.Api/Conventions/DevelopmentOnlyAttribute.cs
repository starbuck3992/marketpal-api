namespace MarketPal.Api.Conventions;

/// <summary>
/// Marks a controller as Development-only. DevelopmentOnlyControllerConvention removes it from the
/// MVC application model outside the Development environment, so it is never routed in staging/production.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class DevelopmentOnlyAttribute : Attribute;
