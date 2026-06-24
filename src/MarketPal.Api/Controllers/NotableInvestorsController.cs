using MarketPal.Application.Notable.Dtos;
using MarketPal.Application.Notable.Queries.GetNotableInvestor;
using MarketPal.Application.Notable.Queries.GetNotableInvestorPortfolio;
using MarketPal.Application.Notable.Queries.GetNotableInvestorQuarters;
using MarketPal.Application.Notable.Queries.GetNotableInvestors;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Authorize]
[Route("notable-investors")]
public class NotableInvestorsController(ISender sender) : ControllerBase
{
    private const int DefaultPortfolioLimit = 50;
    private const int MaxPortfolioLimit = 500;

    [HttpGet]
    [ProducesResponseType(typeof(List<NotableInvestorListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<NotableInvestorListItemDto>>> GetAll(CancellationToken ct)
    {
        var result = await sender.Send(new GetNotableInvestorsQuery(), ct);
        return Ok(result);
    }

    [HttpGet("{slug}")]
    [ProducesResponseType(typeof(NotableInvestorDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NotableInvestorDetailDto>> GetBySlug(string slug, CancellationToken ct)
    {
        var result = await sender.Send(new GetNotableInvestorQuery(slug), ct);
        if (!result.InvestorFound) return NotFound();
        return Ok(result.Detail);
    }

    [HttpGet("{slug}/quarters")]
    [ProducesResponseType(typeof(List<QuarterDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<QuarterDto>>> GetQuarters(string slug, CancellationToken ct)
    {
        var result = await sender.Send(new GetNotableInvestorQuartersQuery(slug), ct);
        if (!result.InvestorFound) return NotFound();
        return Ok(result.Quarters);
    }

    [HttpGet("{slug}/portfolio")]
    [ProducesResponseType(typeof(PortfolioSnapshotDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PortfolioSnapshotDto>> GetPortfolio(
        string slug,
        [FromQuery] int year,
        [FromQuery] int quarter,
        [FromQuery] int? page,
        [FromQuery] int? limit,
        CancellationToken ct)
    {
        var effectivePage = page ?? 0;
        var effectiveLimit = limit ?? DefaultPortfolioLimit;

        if (effectivePage < 0)
            return BadRequest("'page' must be 0 or greater.");
        if (effectiveLimit < 1 || effectiveLimit > MaxPortfolioLimit)
            return BadRequest($"'limit' must be between 1 and {MaxPortfolioLimit}.");

        var result = await sender.Send(
            new GetNotableInvestorPortfolioQuery(slug, year, quarter, effectivePage, effectiveLimit), ct);

        return result.Outcome switch
        {
            GetNotableInvestorPortfolioOutcome.Returned => Ok(result.Snapshot),
            GetNotableInvestorPortfolioOutcome.InvalidQuarter => BadRequest("Quarter must be between 1 and 4."),
            GetNotableInvestorPortfolioOutcome.NotFound => NotFound(),
            _ => StatusCode(500)
        };
    }
}
