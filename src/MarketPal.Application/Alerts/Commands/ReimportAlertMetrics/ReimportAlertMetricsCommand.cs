using MediatR;

namespace MarketPal.Application.Alerts.Commands.ReimportAlertMetrics;

/// <summary>
/// Daily worker job: refresh the period KeyMetrics + Ratios for stocks that have a metric alert on one of
/// those sources, so KM/Ratios alerts fire on time (those tables are otherwise imported only on-demand).
/// </summary>
public record ReimportAlertMetricsCommand : IRequest<ReimportAlertMetricsResult>;

public record ReimportAlertMetricsResult(int StocksRefreshed);
