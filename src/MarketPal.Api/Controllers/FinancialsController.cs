using MarketPal.Application.Financials.Queries.GetBalanceSheets;
using MarketPal.Application.Financials.Queries.GetBalanceSheetForPeriod;
using MarketPal.Application.Financials.Queries.GetEarningsCalendar;
using MarketPal.Application.Financials.Queries.GetInsiderTrades;
using MarketPal.Application.Financials.Queries.GetCashFlowStatements;
using MarketPal.Application.Financials.Queries.GetCashFlowStatementForPeriod;
using MarketPal.Application.Financials.Queries.GetAnalystEstimates;
using MarketPal.Application.Financials.Queries.GetHistoricalPrice;
using MarketPal.Application.Financials.Queries.GetIncomeStatements;
using MarketPal.Application.Financials.Queries.GetIncomeStatementForPeriod;
using MarketPal.Application.Financials.Queries.GetKeyMetrics;
using MarketPal.Application.Financials.Queries.GetKeyMetricsForPeriod;
using MarketPal.Application.Financials.Queries.GetRatios;
using MarketPal.Application.Financials.Queries.GetRatiosForPeriod;
using MarketPal.Application.Financials.Queries.GetTtmMetrics;
using MarketPal.Application.Financials.Queries.GetTtmMetricsBatch;
using MarketPal.Application.Financials.Queries.GetRevenueGeographicSegmentation;
using MarketPal.Application.Financials.Queries.GetRevenueProductSegmentation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
// [Authorize]
[Route("stocks/{ticker}")]
public class FinancialsController(ISender sender) : ControllerBase
{
    private const int DefaultFiscalYearFrom = 2022;
    
    [HttpGet("income-statements")]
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
    public async Task<IActionResult> GetTtmBatch(
        [FromQuery] string[]? tickers, [FromQuery] string[]? properties, CancellationToken ct)
    {
        var result = await sender.Send(new GetTtmMetricsBatchQuery(tickers ?? [], properties), ct);
        return Ok(result);
    }

    [HttpGet("key-metrics")]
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

    // ── Single-period report (one fiscal year + period) — for the earnings → report detail view.
    //    Each mirrors its batch sibling's DTO; YoY is computed vs the prior year; ?properties=CSV
    //    narrows the returned fields (default = all). period ∈ { Q1, Q2, Q3, Q4, FY }.

    [HttpGet("income-statements/{fiscalYear:int}/{period}")]
    public async Task<IActionResult> GetIncomeStatementForPeriod(
        string ticker, int fiscalYear, string period, [FromQuery] string[]? properties, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetIncomeStatementForPeriodQuery(ticker, fiscalYear, period, properties), ct);
        if (!result.StockFound) return NotFound();
        if (!result.ValidPeriod) return BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, or FY.");
        return result.Data is null ? NotFound() : Ok(result.Data);
    }

    [HttpGet("balance-sheets/{fiscalYear:int}/{period}")]
    public async Task<IActionResult> GetBalanceSheetForPeriod(
        string ticker, int fiscalYear, string period, [FromQuery] string[]? properties, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetBalanceSheetForPeriodQuery(ticker, fiscalYear, period, properties), ct);
        if (!result.StockFound) return NotFound();
        if (!result.ValidPeriod) return BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, or FY.");
        return result.Data is null ? NotFound() : Ok(result.Data);
    }

    [HttpGet("cash-flow-statements/{fiscalYear:int}/{period}")]
    public async Task<IActionResult> GetCashFlowStatementForPeriod(
        string ticker, int fiscalYear, string period, [FromQuery] string[]? properties, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetCashFlowStatementForPeriodQuery(ticker, fiscalYear, period, properties), ct);
        if (!result.StockFound) return NotFound();
        if (!result.ValidPeriod) return BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, or FY.");
        return result.Data is null ? NotFound() : Ok(result.Data);
    }

    [HttpGet("key-metrics/{fiscalYear:int}/{period}")]
    public async Task<IActionResult> GetKeyMetricsForPeriod(
        string ticker, int fiscalYear, string period, [FromQuery] string[]? properties, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetKeyMetricsForPeriodQuery(ticker, fiscalYear, period, properties), ct);
        if (!result.StockFound) return NotFound();
        if (!result.ValidPeriod) return BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, or FY.");
        return result.Data is null ? NotFound() : Ok(result.Data);
    }

    [HttpGet("ratios/{fiscalYear:int}/{period}")]
    public async Task<IActionResult> GetRatiosForPeriod(
        string ticker, int fiscalYear, string period, [FromQuery] string[]? properties, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetRatiosForPeriodQuery(ticker, fiscalYear, period, properties), ct);
        if (!result.StockFound) return NotFound();
        if (!result.ValidPeriod) return BadRequest("Invalid period. Use Q1, Q2, Q3, Q4, or FY.");
        return result.Data is null ? NotFound() : Ok(result.Data);
    }

    [HttpGet("revenue-product-segmentation")]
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
    public async Task<IActionResult> GetInsiderTrades(
        string ticker, [FromQuery] DateTime from, [FromQuery] DateTime to, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetInsiderTradesQuery(ticker, from, to), ct);
        if (!result.StockFound) return NotFound();
        return Ok(result.Data);
    }

    [HttpGet("analyst-estimates")]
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
    public async Task<IActionResult> GetHistoricalPrice(
        string ticker, [FromQuery] string from, [FromQuery] string to, CancellationToken ct)
    {
        var result = await sender.Send(new GetHistoricalPriceQuery(ticker, from, to), ct);
        if (!result.StockFound) return NotFound();
        return Ok(result.Data);
    }

    [HttpGet("/earnings-calendar")]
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
