using MarketPal.Application.Investors.Queries.GetInvestor;
using MarketPal.Application.Investors.Queries.GetInvestorHoldingDetail;
using MarketPal.Application.Investors.Queries.GetInvestorHoldings;
using MarketPal.Application.Investors.Queries.GetInvestorPerformance;
using MarketPal.Application.Investors.Queries.GetInvestorQuarters;
using MarketPal.Application.Investors.Queries.GetInvestors;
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
        [FromQuery] string? filter,
        [FromQuery] string? sort,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetInvestorsQuery(
            Filter: filter ?? "featured",
            Sort: sort ?? "aum",
            Page: page ?? 1,
            PageSize: pageSize ?? 50), ct);
        return Ok(result);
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
        [FromQuery] string? type,
        [FromQuery] string? sort,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetInvestorHoldingsQuery(
            Slug: slug,
            Year: year,
            Quarter: quarter,
            Type: type ?? "common",
            Sort: sort ?? "biggest-holdings",
            Page: page ?? 1,
            PageSize: pageSize ?? 50), ct);

        if (!result.ValidQuarter) return BadRequest("quarter must be 1-4");
        if (!result.ValidType) return BadRequest("type must be one of: common, options, all");
        if (!result.ValidSort) return BadRequest("sort must be one of: biggest-holdings, latest-trades, new");
        if (!result.InvestorFound) return NotFound();
        return Ok(result.Snapshot);
    }

    [HttpGet("{slug}/holdings/{ticker}")]
    public async Task<IActionResult> HoldingDetail(string slug, string ticker, CancellationToken ct)
    {
        var result = await sender.Send(new GetInvestorHoldingDetailQuery(slug, ticker), ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("{slug}/performance")]
    public async Task<IActionResult> Performance(string slug, CancellationToken ct)
    {
        var result = await sender.Send(new GetInvestorPerformanceQuery(slug), ct);
        return result is null ? NotFound() : Ok(result);
    }
}
