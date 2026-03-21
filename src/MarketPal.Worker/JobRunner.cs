using MarketPal.Application.DataImport.Commands.ImportBulkBalanceSheets;
using MarketPal.Application.DataImport.Commands.ImportBulkCashFlowStatements;
using MarketPal.Application.DataImport.Commands.ImportBulkCompanyProfiles;
using MarketPal.Application.DataImport.Commands.ImportBulkIncomeStatements;
using MarketPal.Application.DataImport.Commands.ImportBulkKeyMetricsTtm;
using MarketPal.Application.DataImport.Commands.ImportBulkRatiosTtm;
using MarketPal.Application.DataImport.Commands.ImportInsiderTradingLatest;
using MarketPal.Application.DataImport.Commands.ImportPressReleases;
using MarketPal.Application.DataImport.Commands.ImportStockNews;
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
            using var scope = scopeFactory.CreateScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            await RunJobAsync(sender, jobName, ct);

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

    private static async Task RunJobAsync(ISender sender, string jobName, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        switch (jobName)
        {
            case "import-profiles":
                await sender.Send(new ImportBulkCompanyProfilesCommand(), ct);
                break;

            case "import-income-statements":
                await sender.Send(new ImportBulkIncomeStatementsCommand(now.Year, "annual"), ct);
                await sender.Send(new ImportBulkIncomeStatementsCommand(now.Year, "quarter"), ct);
                break;

            case "import-balance-sheets":
                await sender.Send(new ImportBulkBalanceSheetsCommand(now.Year, "annual"), ct);
                await sender.Send(new ImportBulkBalanceSheetsCommand(now.Year, "quarter"), ct);
                break;

            case "import-cash-flow-statements":
                await sender.Send(new ImportBulkCashFlowStatementsCommand(now.Year, "annual"), ct);
                await sender.Send(new ImportBulkCashFlowStatementsCommand(now.Year, "quarter"), ct);
                break;

            case "import-key-metrics-ttm":
                await sender.Send(new ImportBulkKeyMetricsTtmCommand(), ct);
                break;

            case "import-ratios-ttm":
                await sender.Send(new ImportBulkRatiosTtmCommand(), ct);
                break;

            case "import-stock-news":
                await sender.Send(new ImportStockNewsCommand(), ct);
                break;

            case "import-press-releases":
                await sender.Send(new ImportPressReleasesCommand(), ct);
                break;

            case "import-insider-trading":
                await sender.Send(new ImportInsiderTradingLatestCommand(), ct);
                break;

            default:
                throw new ArgumentException($"Unknown job: {jobName}");
        }
    }
}
