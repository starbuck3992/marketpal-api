using MarketPal.Api.Filters;
using MarketPal.Application.DataImport.Commands.ImportBulkBalanceSheets;
using MarketPal.Application.DataImport.Commands.ImportBulkCashFlowStatements;
using MarketPal.Application.DataImport.Commands.ImportBulkCompanyProfiles;
using MarketPal.Application.DataImport.Commands.ImportBulkStockQuotes;
using MarketPal.Application.DataImport.Commands.ImportBulkIncomeStatements;
using MarketPal.Application.DataImport.Commands.ImportBulkKeyMetricsTtm;
using MarketPal.Application.DataImport.Commands.ImportBulkRatiosTtm;
using MarketPal.Application.DataImport.Commands.ImportInsiderTradingLatest;
using MarketPal.Application.DataImport.Commands.ImportInsiderTradingSearch;
using MarketPal.Application.DataImport.Commands.ImportPressReleases;
using MarketPal.Application.DataImport.Commands.ImportStockNews;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Route("admin/import")]
[ApiKeyAuth]
public class AdminImportController(ISender sender) : ControllerBase
{
    [HttpPost("profiles")]
    public async Task<IActionResult> ImportProfiles(CancellationToken ct)
    {
        await sender.Send(new ImportBulkCompanyProfilesCommand(), ct);
        return Ok();
    }

    [HttpPost("stock-quotes")]
    public async Task<IActionResult> ImportStockQuotes(CancellationToken ct)
    {
        await sender.Send(new ImportBulkStockQuotesCommand(), ct);
        return Ok();
    }

    [HttpPost("income-statements")]
    public async Task<IActionResult> ImportIncomeStatements(
        [FromQuery] int year, [FromQuery] string period, CancellationToken ct)
    {
        await sender.Send(new ImportBulkIncomeStatementsCommand(year, period), ct);
        return Ok();
    }

    [HttpPost("balance-sheets")]
    public async Task<IActionResult> ImportBalanceSheets(
        [FromQuery] int year, [FromQuery] string period, CancellationToken ct)
    {
        await sender.Send(new ImportBulkBalanceSheetsCommand(year, period), ct);
        return Ok();
    }

    [HttpPost("cash-flow-statements")]
    public async Task<IActionResult> ImportCashFlowStatements(
        [FromQuery] int year, [FromQuery] string period, CancellationToken ct)
    {
        await sender.Send(new ImportBulkCashFlowStatementsCommand(year, period), ct);
        return Ok();
    }
    
    [HttpPost("key-metrics-ttm")]
    public async Task<IActionResult> ImportKeyMetricsTtm(CancellationToken ct)
    {
        await sender.Send(new ImportBulkKeyMetricsTtmCommand(), ct);
        return Ok();
    }

    [HttpPost("ratios-ttm")]
    public async Task<IActionResult> ImportRatiosTtm(CancellationToken ct)
    {
        await sender.Send(new ImportBulkRatiosTtmCommand(), ct);
        return Ok();
    }

    [HttpPost("stock-news")]
    public async Task<IActionResult> ImportStockNews(
        [FromQuery] int? page, [FromQuery] int? limit, CancellationToken ct)
    {
        await sender.Send(new ImportStockNewsCommand(page ?? 0, limit ?? 100), ct);
        return Ok();
    }

    [HttpPost("press-releases")]
    public async Task<IActionResult> ImportPressReleases(
        [FromQuery] int? page, [FromQuery] int? limit, CancellationToken ct)
    {
        await sender.Send(new ImportPressReleasesCommand(page ?? 0, limit ?? 100), ct);
        return Ok();
    }

    [HttpPost("insider-trading-latest")]
    public async Task<IActionResult> ImportInsiderTradingLatest(
        [FromQuery] int? page, [FromQuery] int? limit, CancellationToken ct)
    {
        await sender.Send(new ImportInsiderTradingLatestCommand(page ?? 0, limit ?? 100), ct);
        return Ok();
    }

    [HttpPost("insider-trading-search")]
    public async Task<IActionResult> ImportInsiderTradingSearch(
        [FromQuery] string symbol, [FromQuery] int? page, [FromQuery] int? limit, CancellationToken ct)
    {
        await sender.Send(new ImportInsiderTradingSearchCommand(symbol, page ?? 0, limit ?? 100), ct);
        return Ok();
    }

    // [HttpPost("seed-historical-financials")]
    // public async Task<IActionResult> SeedHistoricalFinancials(CancellationToken ct)
    // {
    //     int[] years = [2020, 2021, 2022, 2023, 2024, 2025, 2026];
    //     string[] periods = ["quarter", "annual"];
    //
    //     foreach (var year in years)
    //     {
    //         foreach (var period in periods)
    //         {
    //             await sender.Send(new ImportBulkIncomeStatementsCommand(year, period), ct);
    //             await sender.Send(new ImportBulkCashFlowStatementsCommand(year, period), ct);
    //             await sender.Send(new ImportBulkBalanceSheetsCommand(year, period), ct);
    //         }
    //     }
    //
    //     return Ok("Historical financials seeded for 2020-2026, quarter + annual.");
    // }
}
