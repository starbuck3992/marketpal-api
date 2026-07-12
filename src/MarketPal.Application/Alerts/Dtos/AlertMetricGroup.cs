namespace MarketPal.Application.Alerts.Dtos;

/// <summary>
/// One source's alertable metrics for the FE picker, e.g. Source = "IncomeStatement",
/// Metrics = ["Revenue", "NetIncome", ...]. Metric names are the exact tokens accepted by
/// POST /alerts/metric.
/// </summary>
public record AlertMetricGroup(string Source, List<string> Metrics);
