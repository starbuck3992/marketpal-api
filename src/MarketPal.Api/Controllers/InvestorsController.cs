using Gridify;
using MarketPal.Application.Investors.Queries.GetInvestor;
using MarketPal.Application.Investors.Queries.GetInvestorHoldingDetail;
using MarketPal.Application.Investors.Queries.GetInvestorHoldings;
using MarketPal.Application.Investors.Queries.GetInvestorPerformance;
using MarketPal.Application.Investors.Queries.GetInvestorPerformanceSeries;
using MarketPal.Application.Investors.Queries.GetInvestorQuarterlyPerformance;
using MarketPal.Application.Investors.Queries.GetInvestorsPerformanceSeries;
using MarketPal.Application.Investors.Queries.GetInvestorsPerformanceStats;
using MarketPal.Application.Investors.Queries.GetInvestorQuarters;
using MarketPal.Application.Investors.Queries.GetInvestors;
using MarketPal.Application.Investors.Queries.GetInvestorTransactions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Route("investors")]
[Authorize]
public class InvestorsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] bool? featured,
        [FromQuery] bool? tracked,
        [FromQuery] GridifyQuery gridify,
        [FromQuery] bool? slim,
        CancellationToken ct)
    {
        // tracked=true → all active filers we've synced (featured + previously-featured,
        // anyone with performance data); powers the track-record scatter. Overrides featured.
        var result = await sender.Send(
            new GetInvestorsQuery(featured ?? true, gridify, slim ?? false, tracked ?? false), ct);
        if (!result.ValidGridQuery) return BadRequest(result.GridError);
        return Ok(result.List);
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Get(string slug, CancellationToken ct)
    {
        var result = await sender.Send(new GetInvestorQuery(slug), ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("{slug}/quarters")]
    public async Task<IActionResult> Quarters(string slug, CancellationToken ct)
    {
        var result = await sender.Send(new GetInvestorQuartersQuery(slug), ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("{slug}/holdings")]
    public async Task<IActionResult> Holdings(
        string slug,
        [FromQuery] int year,
        [FromQuery] int quarter,
        [FromQuery] GridifyQuery gridify,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetInvestorHoldingsQuery(slug, year, quarter, gridify), ct);

        if (!result.ValidQuarter) return BadRequest("quarter must be 1-4");
        if (!result.ValidGridQuery) return BadRequest(result.GridError);
        if (!result.InvestorFound) return NotFound();
        return Ok(result.Snapshot);
    }

    [HttpGet("{slug}/transactions")]
    public async Task<IActionResult> Transactions(
        string slug,
        [FromQuery] GridifyQuery gridify,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetInvestorTransactionsQuery(slug, gridify), ct);
        if (!result.InvestorFound) return NotFound();
        if (!result.ValidGridQuery) return BadRequest(result.GridError);
        return Ok(result.List);
    }

    [HttpGet("{slug}/holdings/{cusip}")]
    public async Task<IActionResult> HoldingDetail(string slug, string cusip, CancellationToken ct)
    {
        var result = await sender.Send(new GetInvestorHoldingDetailQuery(slug, cusip), ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("{slug}/performance")]
    public async Task<IActionResult> Performance(string slug, CancellationToken ct)
    {
        var result = await sender.Send(new GetInvestorPerformanceQuery(slug), ct);
        return result is null ? NotFound() : Ok(result);
    }

    // Literal segment outranks {slug} in route matching, so this never collides
    // with an investor whose slug is "performance".
    [HttpGet("performance/series")]
    public async Task<IActionResult> AggregatePerformanceSeries(CancellationToken ct)
    {
        var result = await sender.Send(new GetInvestorsPerformanceSeriesQuery(), ct);
        return Ok(result);
    }

    /// <summary>"X of N curated investors beat the S&amp;P 500" per horizon — list-page headline stat.</summary>
    [HttpGet("performance/stats")]
    public async Task<IActionResult> PerformanceStats(CancellationToken ct)
    {
        var result = await sender.Send(new GetInvestorsPerformanceStatsQuery(), ct);
        return Ok(result);
    }

    [HttpGet("{slug}/performance/series")]
    public async Task<IActionResult> PerformanceSeries(string slug, CancellationToken ct)
    {
        var result = await sender.Send(new GetInvestorPerformanceSeriesQuery(slug), ct);
        if (!result.InvestorFound) return NotFound();
        return Ok(result.Series);
    }

    /// <summary>Per-quarter (non-cumulative) returns vs the S&amp;P 500 — the FE's quarterly bar chart.</summary>
    [HttpGet("{slug}/performance/quarterly")]
    public async Task<IActionResult> QuarterlyPerformance(string slug, CancellationToken ct)
    {
        var result = await sender.Send(new GetInvestorQuarterlyPerformanceQuery(slug), ct);
        if (!result.InvestorFound) return NotFound();
        return Ok(result.Data);
    }
}
