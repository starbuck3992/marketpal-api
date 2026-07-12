using MarketPal.Application.Financials.Dtos;
using MarketPal.Application.Financials.Queries.GetBalanceSheets;
using MarketPal.Application.Financials.Queries.GetBalanceSheetsBatch;
using MarketPal.Application.Financials.Queries.GetEarningsCalendar;
using MarketPal.Application.Financials.Queries.GetInsiderTrades;
using MarketPal.Application.Financials.Queries.GetCashFlowStatements;
using MarketPal.Application.Financials.Queries.GetCashFlowStatementsBatch;
using MarketPal.Application.Financials.Queries.GetAnalystEstimates;
using MarketPal.Application.Financials.Queries.GetHistoricalPrice;
using MarketPal.Application.Financials.Queries.GetIncomeStatements;
using MarketPal.Application.Financials.Queries.GetIncomeStatementsBatch;
using MarketPal.Application.Financials.Queries.GetKeyMetrics;
using MarketPal.Application.Financials.Queries.GetKeyMetricsBatch;
using MarketPal.Application.Financials.Queries.GetRatios;
using MarketPal.Application.Financials.Queries.GetRatiosBatch;
using MarketPal.Application.Financials.Queries.GetTtmMetrics;
using MarketPal.Application.Financials.Queries.GetTtmMetricsBatch;
using MarketPal.Application.Financials.Queries.GetRevenueGeographicSegmentation;
using MarketPal.Application.Financials.Queries.GetRevenueProductSegmentation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Authorize]
[Route("stocks/{ticker}")]
public class FinancialsController(ISender sender) : ControllerBase
{
    private const int DefaultFiscalYearFrom = 2022;
    private const int MaxBatchItems = 100; // cap batch bodies — /key-metrics & /ratios trigger a per-item FMP import


    [HttpGet("income-statements")]
    [ProducesResponseType(typeof(List<IncomeStatementDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetIncomeStatements(
        string ticker,
        [FromQuery] int? fiscalYearFrom,
        [FromQuery] string period,
        [FromQuery] string[]? properties,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new GetIncomeStatementsQuery(ticker, fiscalYearFrom ?? DefaultFiscalYearFrom, period, properties), ct);
        if (!result.StockFound) return NotFound();
        if (!result.ValidPeriod) return BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, FY, or quarter.");
        return Ok(result.Data);
    }

    [HttpGet("balance-sheets")]
    [ProducesResponseType(typeof(List<BalanceSheetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBalanceSheets(
        string ticker,
        [FromQuery] int? fiscalYearFrom,
        [FromQuery] string period,
        [FromQuery] string[]? properties,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new GetBalanceSheetsQuery(ticker, fiscalYearFrom ?? DefaultFiscalYearFrom, period, properties), ct);
        if (!result.StockFound) return NotFound();
        if (!result.ValidPeriod) return BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, FY, or quarter.");
        return Ok(result.Data);
    }

    [HttpGet("cash-flow-statements")]
    [ProducesResponseType(typeof(List<CashFlowStatementDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCashFlowStatements(
        string ticker,
        [FromQuery] int? fiscalYearFrom,
        [FromQuery] string period,
        [FromQuery] string[]? properties,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new GetCashFlowStatementsQuery(ticker, fiscalYearFrom ?? DefaultFiscalYearFrom, period, properties), ct);
        if (!result.StockFound) return NotFound();
        if (!result.ValidPeriod) return BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, FY, or quarter.");
        return Ok(result.Data);
    }
    
    // Unified TTM — merges key metrics + ratios + derived (EBITDA, Equity, net/gross debt)
    // into one response. ?properties=... narrows the returned fields.
    [HttpGet("ttm")]
    [ProducesResponseType(typeof(TtmMetricsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTtm(
        string ticker, [FromQuery] string[]? properties, CancellationToken ct)
    {
        var result = await sender.Send(new GetTtmMetricsQuery(ticker, properties), ct);
        if (!result.StockFound) return NotFound();
        return Ok(result.Data);
    }

    // Batch TTM — absolute route (outside the {ticker} group) so multiple tickers can be
    // requested at once for comparison/list views. Returns an array of { ticker, data }.
    [HttpGet("/financials/ttm")]
    [ProducesResponseType(typeof(List<TtmMetricsBatchItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTtmBatch(
        [FromQuery] string[]? tickers, [FromQuery] string[]? properties, CancellationToken ct)
    {
        var result = await sender.Send(new GetTtmMetricsBatchQuery(tickers ?? [], properties), ct);
        return Ok(result);
    }

    [HttpGet("key-metrics")]
    [ProducesResponseType(typeof(List<KeyMetricsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetKeyMetrics(
        string ticker,
        [FromQuery] string period,
        [FromQuery] int? fiscalYearFrom,
        [FromQuery] string[]? properties,
        CancellationToken ct)
    {
        if (period is not ("FY" or "quarter"))
            return BadRequest("Invalid period. Valid values: FY, quarter");
        var result = await sender.Send(new GetKeyMetricsQuery(ticker, period, fiscalYearFrom ?? DefaultFiscalYearFrom, properties), ct);
        if (!result.StockFound) return NotFound();
        return Ok(result.Data);
    }

    [HttpGet("ratios")]
    [ProducesResponseType(typeof(List<RatiosDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRatios(
        string ticker,
        [FromQuery] string period,
        [FromQuery] int? fiscalYearFrom,
        [FromQuery] string[]? properties,
        CancellationToken ct)
    {
        if (period is not ("FY" or "quarter"))
            return BadRequest("Invalid period. Valid values: FY, quarter");
        var result = await sender.Send(new GetRatiosQuery(ticker, period, fiscalYearFrom ?? DefaultFiscalYearFrom, properties), ct);
        if (!result.StockFound) return NotFound();
        return Ok(result.Data);
    }

    // ── Batch report (per-tuple) — one report cell per { ticker, fiscalYear, period }, for the
    //    earnings → report detail / comparison views. POST so callers can request many cells (each its
    //    own period) in one round-trip; a single full report is a one-item batch. ?properties=CSV narrows
    //    fields on every cell (default = all). period ∈ { Q1, Q2, Q3, Q4, FY }. Each cell's `data` is null
    //    when there's no report for that stock/period. Absolute routes so they're not under {ticker}.

    [HttpPost("/financials/income-statements")]
    [ProducesResponseType(typeof(List<ReportItem<IncomeStatementDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetIncomeStatementsBatch(
        [FromBody] List<ReportPeriodRequest> items, [FromQuery] string[]? properties, CancellationToken ct)
    {
        if (items is null || items.Count == 0)
            return BadRequest("Provide at least one { ticker, fiscalYear, period } item.");
        if (items.Count > MaxBatchItems)
            return BadRequest($"Provide at most {MaxBatchItems} items per request.");
        return Ok(await sender.Send(new GetIncomeStatementsBatchQuery(items, properties), ct));
    }

    [HttpPost("/financials/balance-sheets")]
    [ProducesResponseType(typeof(List<ReportItem<BalanceSheetDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetBalanceSheetsBatch(
        [FromBody] List<ReportPeriodRequest> items, [FromQuery] string[]? properties, CancellationToken ct)
    {
        if (items is null || items.Count == 0)
            return BadRequest("Provide at least one { ticker, fiscalYear, period } item.");
        if (items.Count > MaxBatchItems)
            return BadRequest($"Provide at most {MaxBatchItems} items per request.");
        return Ok(await sender.Send(new GetBalanceSheetsBatchQuery(items, properties), ct));
    }

    [HttpPost("/financials/cash-flow-statements")]
    [ProducesResponseType(typeof(List<ReportItem<CashFlowStatementDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetCashFlowStatementsBatch(
        [FromBody] List<ReportPeriodRequest> items, [FromQuery] string[]? properties, CancellationToken ct)
    {
        if (items is null || items.Count == 0)
            return BadRequest("Provide at least one { ticker, fiscalYear, period } item.");
        if (items.Count > MaxBatchItems)
            return BadRequest($"Provide at most {MaxBatchItems} items per request.");
        return Ok(await sender.Send(new GetCashFlowStatementsBatchQuery(items, properties), ct));
    }

    [HttpPost("/financials/key-metrics")]
    [ProducesResponseType(typeof(List<ReportItem<KeyMetricsDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetKeyMetricsBatch(
        [FromBody] List<ReportPeriodRequest> items, [FromQuery] string[]? properties, CancellationToken ct)
    {
        if (items is null || items.Count == 0)
            return BadRequest("Provide at least one { ticker, fiscalYear, period } item.");
        if (items.Count > MaxBatchItems)
            return BadRequest($"Provide at most {MaxBatchItems} items per request.");
        return Ok(await sender.Send(new GetKeyMetricsBatchQuery(items, properties), ct));
    }

    [HttpPost("/financials/ratios")]
    [ProducesResponseType(typeof(List<ReportItem<RatiosDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetRatiosBatch(
        [FromBody] List<ReportPeriodRequest> items, [FromQuery] string[]? properties, CancellationToken ct)
    {
        if (items is null || items.Count == 0)
            return BadRequest("Provide at least one { ticker, fiscalYear, period } item.");
        if (items.Count > MaxBatchItems)
            return BadRequest($"Provide at most {MaxBatchItems} items per request.");
        return Ok(await sender.Send(new GetRatiosBatchQuery(items, properties), ct));
    }

    [HttpGet("revenue-product-segmentation")]
    [ProducesResponseType(typeof(List<RevenueProductSegmentationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRevenueProductSegmentation(
        string ticker, [FromQuery] int? fiscalYearFrom, [FromQuery] string period, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetRevenueProductSegmentationQuery(ticker, fiscalYearFrom ?? DefaultFiscalYearFrom, period), ct);
        if (!result.StockFound) return NotFound();
        if (!result.ValidPeriod) return BadRequest("Invalid period. Use annual or quarter.");
        return Ok(result.Data);
    }

    [HttpGet("revenue-geographic-segmentation")]
    [ProducesResponseType(typeof(List<RevenueGeographicSegmentationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRevenueGeographicSegmentation(
        string ticker, [FromQuery] int? fiscalYearFrom, [FromQuery] string period, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetRevenueGeographicSegmentationQuery(ticker, fiscalYearFrom ?? DefaultFiscalYearFrom, period), ct);
        if (!result.StockFound) return NotFound();
        if (!result.ValidPeriod) return BadRequest("Invalid period. Use annual or quarter.");
        return Ok(result.Data);
    }

    [HttpGet("insider-trading")]
    [ProducesResponseType(typeof(List<InsiderTradeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInsiderTrades(
        string ticker, [FromQuery] DateTime from, [FromQuery] DateTime to, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetInsiderTradesQuery(ticker, from, to), ct);
        if (!result.StockFound) return NotFound();
        return Ok(result.Data);
    }

    [HttpGet("analyst-estimates")]
    [ProducesResponseType(typeof(List<AnalystEstimateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAnalystEstimates(
        string ticker, [FromQuery] int? fiscalYearFrom, [FromQuery] string period, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetAnalystEstimatesQuery(ticker, fiscalYearFrom ?? DefaultFiscalYearFrom, period), ct);
        if (!result.StockFound) return NotFound();
        if (!result.ValidPeriod) return BadRequest("Invalid period. Use FY, Q1, Q2, Q3, Q4, or quarter.");
        return Ok(result.Data);
    }

    [HttpGet("historical-price")]
    [ProducesResponseType(typeof(List<HistoricalPriceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHistoricalPrice(
        string ticker, [FromQuery] string from, [FromQuery] string to, CancellationToken ct)
    {
        var result = await sender.Send(new GetHistoricalPriceQuery(ticker, from, to), ct);
        if (!result.StockFound) return NotFound();
        return Ok(result.Data);
    }

    [HttpGet("/earnings-calendar")]
    [ProducesResponseType(typeof(List<EarningsCalendarDayDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetEarningsCalendar(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        [FromQuery] int? limit,
        [FromQuery] string[]? tickers,
        CancellationToken ct)
    {
        if (from > to)
            return BadRequest("'from' must be before or equal to 'to'.");

        var effectiveLimit = limit ?? 5;
        if (effectiveLimit < 1)
            return BadRequest("'limit' must be greater than 0.");

        IReadOnlyCollection<string>? tickerList = HttpContext.Request.Query.ContainsKey("tickers")
            ? tickers ?? []
            : null;

        var result = await sender.Send(
            new GetEarningsCalendarQuery(from, to, effectiveLimit, tickerList), ct);
        return Ok(result);
    }
}
