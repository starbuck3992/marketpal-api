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
    [HttpGet]
    public async Task<ActionResult<List<NotableInvestorListItemDto>>> GetAll(CancellationToken ct)
    {
        var result = await sender.Send(new GetNotableInvestorsQuery(), ct);
        return Ok(result);
    }

    [HttpGet("{slug}")]
    public async Task<ActionResult<NotableInvestorDetailDto>> GetBySlug(string slug, CancellationToken ct)
    {
        var result = await sender.Send(new GetNotableInvestorQuery(slug), ct);
        if (!result.InvestorFound) return NotFound();
        return Ok(result.Detail);
    }

    [HttpGet("{slug}/quarters")]
    public async Task<ActionResult<List<QuarterDto>>> GetQuarters(string slug, CancellationToken ct)
    {
        var result = await sender.Send(new GetNotableInvestorQuartersQuery(slug), ct);
        if (!result.InvestorFound) return NotFound();
        return Ok(result.Quarters);
    }

    [HttpGet("{slug}/portfolio")]
    public async Task<ActionResult<PortfolioSnapshotDto>> GetPortfolio(
        string slug,
        [FromQuery] int year,
        [FromQuery] int quarter,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetNotableInvestorPortfolioQuery(slug, year, quarter), ct);

        return result.Outcome switch
        {
            GetNotableInvestorPortfolioOutcome.Returned => Ok(result.Snapshot),
            GetNotableInvestorPortfolioOutcome.InvalidQuarter => BadRequest("Quarter must be between 1 and 4."),
            GetNotableInvestorPortfolioOutcome.NotFound => NotFound(),
            _ => StatusCode(500)
        };
    }
}
