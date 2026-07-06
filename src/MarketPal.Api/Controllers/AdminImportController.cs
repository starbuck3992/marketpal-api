using MarketPal.Api.Filters;
using MarketPal.Application.Common;
using MarketPal.Application.DataImport.Commands.ImportBulkBalanceSheets;
using MarketPal.Application.DataImport.Commands.ImportBulkCashFlowStatements;
using MarketPal.Application.DataImport.Commands.ImportBulkCompanyProfiles;
using MarketPal.Application.DataImport.Commands.ImportBulkStockQuotes;
using MarketPal.Application.DataImport.Commands.ImportBulkIncomeStatements;
using MarketPal.Application.DataImport.Commands.ImportBulkKeyMetricsTtm;
using MarketPal.Application.DataImport.Commands.ImportBulkRatiosTtm;
using MarketPal.Application.DataImport.Commands.ImportInsiderTradingLatest;
using MarketPal.Application.DataImport.Commands.ImportEarningsCalendar;
using MarketPal.Application.DataImport.Commands.ImportBulkStockHolders;
using MarketPal.Application.DataImport.Commands.ImportInsiderTradingSearch;
using MarketPal.Application.DataImport.Commands.ImportStockHolders;
using MarketPal.Application.DataImport.Commands.ImportPressReleases;
using MarketPal.Application.DataImport.Commands.ImportStockNews;
using MarketPal.Application.DataImport.Commands.ImportSymbolChanges;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Route("admin/import")]
[ApiKeyAuth]
public class AdminImportController(ISender sender) : ControllerBase
{
    [HttpPost("profiles")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportProfiles(CancellationToken ct)
    {
        await sender.Send(new ImportBulkCompanyProfilesCommand(), ct);
        return Ok();
    }

    /// <summary>
    /// Refresh the ticker-rename table from FMP (append-only). Also worker job `import-symbol-changes`.
    /// `?limit=` sets how many most-recent renames to pull (default 250 for the daily run;
    /// pass ~10000 for a one-time full-history seed back to 1969).
    /// </summary>
    [HttpPost("symbol-changes")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportSymbolChanges([FromQuery] int? limit, CancellationToken ct)
    {
        var command = limit.HasValue ? new ImportSymbolChangesCommand(limit.Value) : new ImportSymbolChangesCommand();
        var result = await sender.Send(command, ct);
        return Ok(result);
    }

    /// <summary>
    /// Pre-warm the all-holders cache for EVERY stock the curated filers hold (latest quarter,
    /// already-cached symbols skipped). maxSymbols caps the run for rate-limited keys.
    /// </summary>
    [HttpPost("stock-holders-bulk")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportStockHoldersBulk(
        [FromQuery] int? maxSymbols, [FromQuery] int? maxPagesPerSymbol, CancellationToken ct)
    {
        var result = await sender.Send(
            new ImportBulkStockHoldersCommand(maxSymbols, maxPagesPerSymbol ?? 30), ct);
        return Ok(result);
    }

    /// <summary>Pre-warm/refresh the all-holders cache for one stock+quarter (maxPages caps FMP calls for testing).</summary>
    [HttpPost("stock-holders")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportStockHolders(
        [FromQuery] string symbol, [FromQuery] int year, [FromQuery] int quarter,
        [FromQuery] int? maxPages, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(symbol)) return BadRequest("symbol query param is required");
        if (quarter is < 1 or > 4) return BadRequest("quarter must be 1-4");

        var result = await sender.Send(
            new ImportStockHoldersCommand(symbol, year, quarter, maxPages ?? 30), ct);
        return Ok(result);
    }

    [HttpPost("stock-quotes")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportStockQuotes([FromQuery] int? maxParts, CancellationToken ct)
    {
        await sender.Send(new ImportBulkStockQuotesCommand(maxParts), ct);
        return Ok();
    }

    [HttpPost("income-statements")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ImportIncomeStatements(
        [FromQuery] int year, [FromQuery] string period, CancellationToken ct)
    {
        if (!PeriodMapper.IsValid(period))
            return BadRequest("Invalid period. Valid values: FY, Q1, Q2, Q3, Q4");
        await sender.Send(new ImportBulkIncomeStatementsCommand(year, period), ct);
        return Ok();
    }

    [HttpPost("balance-sheets")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ImportBalanceSheets(
        [FromQuery] int year, [FromQuery] string period, CancellationToken ct)
    {
        if (!PeriodMapper.IsValid(period))
            return BadRequest("Invalid period. Valid values: FY, Q1, Q2, Q3, Q4");
        await sender.Send(new ImportBulkBalanceSheetsCommand(year, period), ct);
        return Ok();
    }

    [HttpPost("cash-flow-statements")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ImportCashFlowStatements(
        [FromQuery] int year, [FromQuery] string period, CancellationToken ct)
    {
        if (!PeriodMapper.IsValid(period))
            return BadRequest("Invalid period. Valid values: FY, Q1, Q2, Q3, Q4");
        await sender.Send(new ImportBulkCashFlowStatementsCommand(year, period), ct);
        return Ok();
    }
    
    [HttpPost("key-metrics-ttm")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportKeyMetricsTtm(CancellationToken ct)
    {
        await sender.Send(new ImportBulkKeyMetricsTtmCommand(), ct);
        return Ok();
    }

    [HttpPost("ratios-ttm")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportRatiosTtm(CancellationToken ct)
    {
        await sender.Send(new ImportBulkRatiosTtmCommand(), ct);
        return Ok();
    }

    [HttpPost("stock-news")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportStockNews(
        [FromQuery] int? page, [FromQuery] int? limit, CancellationToken ct)
    {
        await sender.Send(new ImportStockNewsCommand(page ?? 0, limit ?? 100), ct);
        return Ok();
    }

    [HttpPost("press-releases")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportPressReleases(
        [FromQuery] int? page, [FromQuery] int? limit, CancellationToken ct)
    {
        await sender.Send(new ImportPressReleasesCommand(page ?? 0, limit ?? 100), ct);
        return Ok();
    }

    [HttpPost("insider-trading-latest")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportInsiderTradingLatest(
        [FromQuery] int? page, [FromQuery] int? limit, CancellationToken ct)
    {
        await sender.Send(new ImportInsiderTradingLatestCommand(page ?? 0, limit ?? 100), ct);
        return Ok();
    }

    [HttpPost("earnings-calendar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportEarningsCalendar(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct)
    {
        await sender.Send(new ImportEarningsCalendarCommand(from, to), ct);
        return Ok();
    }

    [HttpPost("insider-trading-search")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportInsiderTradingSearch(
        [FromQuery] string symbol, [FromQuery] int? page, [FromQuery] int? limit, CancellationToken ct)
    {
        await sender.Send(new ImportInsiderTradingSearchCommand(symbol, page ?? 0, limit ?? 100), ct);
        return Ok();
    }

    // [HttpPost("seed-historical-financials")]
    // public async Task<IActionResult> SeedHistoricalFinancials(CancellationToken ct)
    // {
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2020, "Q2"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2020, "Q2"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2020, "Q2"), ct);
        
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2020, "Q3"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2020, "Q3"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2020, "Q3"), ct);
        
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2020, "Q4"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2020, "Q4"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2020, "Q4"), ct);
        
        
        
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2021, "Q2"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2021, "Q2"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2021, "Q2"), ct);
        
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2021, "Q3"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2021, "Q3"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2021, "Q3"), ct);
        
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2021, "Q4"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2021, "Q4"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2021, "Q4"), ct);
        //
        //
        //
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2022, "Q2"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2022, "Q2"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2022, "Q2"), ct);
        //
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2022, "Q3"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2022, "Q3"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2022, "Q3"), ct);
        //
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2022, "Q4"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2022, "Q4"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2022, "Q4"), ct);
        //
        //
        //
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2023, "Q2"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2023, "Q2"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2023, "Q2"), ct);
        //
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2023, "Q3"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2023, "Q3"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2023, "Q3"), ct);
        //
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2023, "Q4"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2023, "Q4"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2023, "Q4"), ct);
        //
        //
        //
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2024, "Q2"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2024, "Q2"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2024, "Q2"), ct);
        //
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2024, "Q3"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2024, "Q3"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2024, "Q3"), ct);
        //
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2024, "Q4"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2024, "Q4"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2024, "Q4"), ct);
        //
        //
        //
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2025, "Q2"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2025, "Q2"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2025, "Q2"), ct);
        //
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2025, "Q3"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2025, "Q3"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2025, "Q3"), ct);
        //
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2025, "Q4"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2025, "Q4"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2025, "Q4"), ct);
        //
        //
        //
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2026, "Q2"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2026, "Q2"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2026, "Q2"), ct);
        //
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2026, "Q3"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2026, "Q3"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2026, "Q3"), ct);
        //
        // await sender.Send(new ImportBulkIncomeStatementsCommand(2026, "Q4"), ct);
        // await sender.Send(new ImportBulkCashFlowStatementsCommand(2026, "Q4"), ct);
        // await sender.Send(new ImportBulkBalanceSheetsCommand(2026, "Q4"), ct);
        
    //     return Ok("Historical financials seeded for 2020-2026, Q2-Q4.");
    // }
}
