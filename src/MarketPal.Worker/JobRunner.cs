using MarketPal.Application.DataImport.Commands.CheckNewFilings;
using MarketPal.Application.DataImport.Commands.ImportBulkBalanceSheets;
using MarketPal.Application.DataImport.Commands.ImportBulkStockHolders;
using MarketPal.Application.DataImport.Commands.ImportSymbolChanges;
using MarketPal.Application.DataImport.Commands.ImportBulkCashFlowStatements;
using MarketPal.Application.DataImport.Commands.ImportBulkCompanyProfiles;
using MarketPal.Application.DataImport.Commands.ImportBulkStockQuotes;
using MarketPal.Application.DataImport.Commands.ImportBulkIncomeStatements;
using MarketPal.Application.DataImport.Commands.ImportBulkKeyMetricsTtm;
using MarketPal.Application.DataImport.Commands.ImportBulkRatiosTtm;
using MarketPal.Application.DataImport.Commands.ImportEarningsCalendar;
using MarketPal.Application.DataImport.Commands.ImportInsiderTradingLatest;
using MarketPal.Application.DataImport.Commands.ImportPressReleases;
using MarketPal.Application.DataImport.Commands.ImportSp500HistoricalPrices;
using MarketPal.Application.DataImport.Commands.ImportStockNews;
using MarketPal.Application.Tokens.Commands.RenewTokenBalances;
using MarketPal.Application.Alerts.Commands.EvaluateAlerts;
using MarketPal.Application.Alerts.Commands.ReimportAlertMetrics;
using MediatR;

namespace MarketPal.Worker;

public class JobRunner(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<JobRunner> logger,
    IHostApplicationLifetime lifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var jobName = configuration["Job"]
                      ?? throw new InvalidOperationException(
                          "Job name not specified. Pass --Job <name> as argument.");

        logger.LogInformation("Starting job: {Job}", jobName);

        try
        {
            await RunJobAsync(jobName, ct);

            logger.LogInformation("Job {Job} completed successfully", jobName);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Job {Job} failed", jobName);
            Environment.ExitCode = 1;
        }
        finally
        {
            lifetime.StopApplication();
        }
    }

    private async Task RunJobAsync(string jobName, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        switch (jobName)
        {
            case "import-profiles":
                await SendInNewScope<ImportBulkCompanyProfilesCommand>(scopeFactory, new(), ct);
                break;

            case "import-stock-quotes":
                await SendInNewScope<ImportBulkStockQuotesCommand>(scopeFactory, new(), ct);
                break;

            case "import-financials-current-year":
                await ImportFinancialsForYear(scopeFactory, now.Year, ct);
                break;

            case "import-financials-previous-year":
                await ImportFinancialsForYear(scopeFactory, now.Year - 1, ct);
                break;

            case "import-financials-older":
                await ImportFinancialsForYear(scopeFactory, now.Year - 2, ct);
                break;

            case "import-key-metrics-ttm":
                await SendInNewScope<ImportBulkKeyMetricsTtmCommand>(scopeFactory, new(), ct);
                break;

            case "import-ratios-ttm":
                await SendInNewScope<ImportBulkRatiosTtmCommand>(scopeFactory, new(), ct);
                break;

            case "import-stock-news":
                await SendInNewScope<ImportStockNewsCommand>(scopeFactory, new(), ct);
                break;

            case "import-press-releases":
                await SendInNewScope<ImportPressReleasesCommand>(scopeFactory, new(), ct);
                break;

            case "import-insider-trading":
                await SendInNewScope<ImportInsiderTradingLatestCommand>(scopeFactory, new(), ct);
                break;

            case "import-earnings-calendar":
                var today = DateOnly.FromDateTime(now);
                await SendInNewScope<ImportEarningsCalendarCommand>(
                    scopeFactory,
                    new(today.AddMonths(-1), today.AddMonths(6)),
                    ct);
                break;

            case "import-sp500-historical-prices":
                await SendInNewScope<ImportSp500HistoricalPricesCommand, ImportSp500HistoricalPricesResult>(scopeFactory, new(), ct);
                break;

            case "renew-token-balances":
                await SendInNewScope<RenewTokenBalancesCommand>(scopeFactory, new(), ct);
                break;

            case "import-symbol-changes":
                await SendInNewScope<ImportSymbolChangesCommand, ImportSymbolChangesResult>(scopeFactory, new(), ct);
                break;

            case "check-13f-filings":
                await SendInNewScope<CheckNewFilingsCommand, CheckNewFilingsResult>(scopeFactory, new(), ct);
                break;

            case "import-stock-holders-bulk":
                await SendInNewScope<ImportBulkStockHoldersCommand, ImportBulkStockHoldersResult>(scopeFactory, new(), ct);
                break;

            // Alerting (Card 2): refresh the lazily-imported KM/Ratios for alerted stocks, then evaluate.
            case "reimport-alert-metrics":
                await SendInNewScope<ReimportAlertMetricsCommand, ReimportAlertMetricsResult>(scopeFactory, new(), ct);
                break;

            case "evaluate-alerts":
                await SendInNewScope<EvaluateAlertsCommand>(scopeFactory, new(), ct);
                break;

            default:
                throw new ArgumentException($"Unknown job: {jobName}");
        }
    }

    private static readonly string[] AllPeriods = ["FY", "Q1", "Q2", "Q3", "Q4"];

    private static async Task ImportFinancialsForYear(IServiceScopeFactory scopeFactory, int year, CancellationToken ct)
    {
        foreach (var period in AllPeriods)
        {
            await SendInNewScope<ImportBulkIncomeStatementsCommand>(scopeFactory, new(year, period), ct);
            await SendInNewScope<ImportBulkBalanceSheetsCommand>(scopeFactory, new(year, period), ct);
            await SendInNewScope<ImportBulkCashFlowStatementsCommand>(scopeFactory, new(year, period), ct);
        }
    }

    private static async Task SendInNewScope<TRequest>(IServiceScopeFactory scopeFactory, TRequest request, CancellationToken ct)
        where TRequest : IRequest
    {
        using var scope = scopeFactory.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        await sender.Send(request, ct);
    }

    // Overload for commands that return a result (the job only cares about completion; the
    // handler logs its own summary).
    private static async Task SendInNewScope<TRequest, TResponse>(IServiceScopeFactory scopeFactory, TRequest request, CancellationToken ct)
        where TRequest : IRequest<TResponse>
    {
        using var scope = scopeFactory.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        await sender.Send(request, ct);
    }
}
