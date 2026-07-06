using System.Reflection;
using MarketPal.Application.Alerts.Dtos;
using MarketPal.Application.Financials.Dtos;

namespace MarketPal.Application.Alerts;

/// <summary>
/// The server-owned allow-list of metrics a metric-threshold alert may target. Derived by
/// reflection from the period financial DTOs (income statement, balance sheet, cash flow,
/// key metrics, ratios) — every <c>decimal?</c> property that is NOT a <c>*YoyGrowth</c>
/// field. TTM and live-quote metrics are deliberately excluded. Computed once and cached.
/// </summary>
public static class AlertMetricCatalog
{
    private static readonly (string Source, Type Dto)[] Sources =
    [
        ("IncomeStatement", typeof(IncomeStatementDto)),
        ("BalanceSheet", typeof(BalanceSheetDto)),
        ("CashFlowStatement", typeof(CashFlowStatementDto)),
        ("KeyMetrics", typeof(KeyMetricsDto)),
        ("Ratios", typeof(RatiosDto))
    ];

    private static readonly Lazy<IReadOnlyList<AlertMetricGroup>> GroupsCache = new(BuildGroups);

    private static readonly Lazy<Dictionary<string, string>> CanonicalByNameCache = new(() =>
    {
        // A metric name can appear under more than one source (e.g. CurrentRatio is on both
        // KeyMetricsDto and RatiosDto), so dedupe with TryAdd rather than ToDictionary.
        var byName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in GroupsCache.Value.SelectMany(g => g.Metrics))
            byName.TryAdd(name, name);
        return byName;
    });

    /// <summary>The catalog grouped by source, for GET /alerts/metrics.</summary>
    public static IReadOnlyList<AlertMetricGroup> GetGroups() => GroupsCache.Value;

    private static readonly Lazy<Dictionary<string, string>> SourceByNameCache = new(() =>
    {
        var bySource = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (source, dto) in Sources)
            foreach (var name in GetMetricNames(dto))
                bySource.TryAdd(name, source); // first source wins for cross-source names (e.g. CurrentRatio)
        return bySource;
    });

    /// <summary>
    /// Returns the canonical (exact-cased) metric name if <paramref name="metricName"/> is a
    /// known alertable metric (case-insensitive), otherwise null.
    /// </summary>
    public static string? Canonicalize(string? metricName)
    {
        if (string.IsNullOrWhiteSpace(metricName)) return null;
        return CanonicalByNameCache.Value.TryGetValue(metricName.Trim(), out var canonical) ? canonical : null;
    }

    /// <summary>
    /// Which financial source ("IncomeStatement" | "BalanceSheet" | "CashFlowStatement" | "KeyMetrics"
    /// | "Ratios") holds <paramref name="metricName"/>, or null if it is not a known alertable metric.
    /// The evaluator uses this to know which table to read the latest value from.
    /// </summary>
    public static string? GetSourceForMetric(string? metricName)
    {
        if (string.IsNullOrWhiteSpace(metricName)) return null;
        return SourceByNameCache.Value.TryGetValue(metricName.Trim(), out var source) ? source : null;
    }

    private static IReadOnlyList<AlertMetricGroup> BuildGroups() =>
        Sources
            .Select(s => new AlertMetricGroup(s.Source, GetMetricNames(s.Dto)))
            .ToList();

    private static List<string> GetMetricNames(Type dto) =>
        dto.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => Nullable.GetUnderlyingType(p.PropertyType) == typeof(decimal)
                        && !p.Name.EndsWith("YoyGrowth", StringComparison.Ordinal))
            .Select(p => p.Name)
            .ToList();
}
