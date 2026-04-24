using System.Collections.Concurrent;
using System.Reflection;

namespace MarketPal.Application.Common;

/// <summary>
/// Nulls out non-requested nullable decimal properties on DTOs.
/// Used by financial endpoints so FE can request only the metrics it needs.
/// </summary>
/// <remarks>
/// Behavior:
/// - Only nullable decimal properties (<c>decimal?</c>) are touched — metadata
///   like Date/Period/FiscalYear remains intact.
/// - Case-insensitive matching (requires the HashSet to be built with
///   <c>StringComparer.OrdinalIgnoreCase</c>).
/// - YoY growth fields (<c>{PropName}YoyGrowth</c>) are auto-included when
///   their base property is requested.
/// - Unknown property names in the requested set are silently ignored.
/// </remarks>
public static class PropertyFilter
{
    private const string YoyGrowthSuffix = "YoyGrowth";

    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> Cache = new();

    /// <summary>
    /// Applies the filter in-place to every DTO in the list. If
    /// <paramref name="requestedProperties"/> is null or empty, the list is
    /// left unchanged (no filtering performed).
    /// </summary>
    public static void Apply<TDto>(IEnumerable<TDto> dtos, HashSet<string>? requestedProperties)
        where TDto : class
    {
        if (requestedProperties is null || requestedProperties.Count == 0) return;

        var filterableProps = Cache.GetOrAdd(typeof(TDto), GetFilterableProperties);
        if (filterableProps.Length == 0) return;

        foreach (var dto in dtos)
            ApplyInternal(dto, requestedProperties, filterableProps);
    }

    /// <summary>
    /// Normalizes an incoming <c>string[]</c> (from the query param) into a
    /// case-insensitive <see cref="HashSet{T}"/>. Returns null if the input
    /// is null/empty, which callers should treat as "no filtering".
    /// </summary>
    public static HashSet<string>? Normalize(IEnumerable<string>? properties)
    {
        if (properties is null) return null;

        var set = properties
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return set.Count == 0 ? null : set;
    }

    private static void ApplyInternal(
        object dto, HashSet<string> requestedProperties, PropertyInfo[] filterableProps)
    {
        foreach (var prop in filterableProps)
        {
            if (!IsRequested(prop.Name, requestedProperties))
                prop.SetValue(dto, null);
        }
    }

    private static bool IsRequested(string propertyName, HashSet<string> requested)
    {
        if (requested.Contains(propertyName)) return true;

        // Auto-include YoY: if this is a {X}YoyGrowth prop and {X} is requested, keep it
        if (propertyName.EndsWith(YoyGrowthSuffix))
        {
            var baseName = propertyName[..^YoyGrowthSuffix.Length];
            return requested.Contains(baseName);
        }

        return false;
    }

    private static PropertyInfo[] GetFilterableProperties(Type type)
    {
        return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => Nullable.GetUnderlyingType(p.PropertyType) == typeof(decimal) && p.CanWrite)
            .ToArray();
    }
}
