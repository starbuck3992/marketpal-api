using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Queries.GetKeyMetrics;
using MarketPal.Application.Financials.Queries.GetRatios;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.Alerts.Commands.ReimportAlertMetrics;

/// <summary>
/// Refreshes period KeyMetrics + Ratios for the (narrow) set of stocks that have an enabled metric alert
/// on a KM/Ratios metric. Reuses the established on-demand import path — the GetKeyMetrics/GetRatios queries
/// import from FMP and persist as a side effect — and clears the change tracker per stock to stay memory-flat.
/// Scoped to alerted stocks only, so FMP call volume stays bounded (one bad ticker is logged and skipped).
/// </summary>
public class ReimportAlertMetricsHandler(
    IAlertRepository alertRepository,
    IStockRepository stockRepository,
    IKeyMetricsRepository keyMetricsRepository,
    ISender sender,
    ILogger<ReimportAlertMetricsHandler> logger)
    : IRequestHandler<ReimportAlertMetricsCommand, ReimportAlertMetricsResult>
{
    public async Task<ReimportAlertMetricsResult> Handle(ReimportAlertMetricsCommand request, CancellationToken ct)
    {
        var metricNames = MarketPal.Application.Alerts.AlertMetricCatalog.GetGroups()
            .Where(g => g.Source is "KeyMetrics" or "Ratios")
            .SelectMany(g => g.Metrics)
            .Distinct()
            .ToList();

        var stockIds = await alertRepository.GetStockIdsWithEnabledMetricInAsync(metricNames, ct);
        if (stockIds.Count == 0)
        {
            logger.LogInformation("ReimportAlertMetrics: no enabled KeyMetrics/Ratios alerts — nothing to refresh.");
            return new ReimportAlertMetricsResult(0);
        }

        var summaries = await stockRepository.GetSummariesByIdsAsync(stockIds, ct);
        var fiscalYearFrom = DateTime.UtcNow.Year - 2; // enough to cover the latest FY + recent quarters

        var refreshed = 0;
        var failed = 0;
        foreach (var stockId in stockIds)
        {
            if (!summaries.TryGetValue(stockId, out var summary)) continue;
            var ticker = summary.Ticker;
            try
            {
                await sender.Send(new GetKeyMetricsQuery(ticker, "FY", fiscalYearFrom), ct);
                await sender.Send(new GetKeyMetricsQuery(ticker, "quarter", fiscalYearFrom), ct);
                await sender.Send(new GetRatiosQuery(ticker, "FY", fiscalYearFrom), ct);
                await sender.Send(new GetRatiosQuery(ticker, "quarter", fiscalYearFrom), ct);
                refreshed++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // A single failing ticker shouldn't abort the whole job.
                failed++;
                logger.LogWarning(ex, "ReimportAlertMetrics: refresh failed for {Ticker}", ticker);
            }
            finally
            {
                keyMetricsRepository.ClearChangeTracker();
            }
        }

        // A whole-run failure (nothing refreshed, every ticker threw) is a systemic FMP/DB outage — let it exit
        // non-zero so Cloud Monitoring pages, rather than silently reporting success while the data goes stale.
        if (refreshed == 0 && failed > 0)
            throw new InvalidOperationException(
                $"ReimportAlertMetrics: all {failed} alerted stocks failed to refresh — likely a systemic FMP/DB failure.");

        logger.LogInformation(
            "ReimportAlertMetrics: refreshed KeyMetrics/Ratios for {Refreshed} of {Total} alerted stocks ({Failed} failed).",
            refreshed, stockIds.Count, failed);
        return new ReimportAlertMetricsResult(refreshed);
    }
}
