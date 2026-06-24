using MarketPal.Application.Analysts.Dtos;
using MarketPal.Application.Analysts.Queries.GetGradesConsensus;
using MarketPal.Application.Analysts.Queries.GetPriceTargetConsensus;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Authorize]
[Route("stocks/{ticker}/analysts")]
public class AnalystsController(ISender sender) : ControllerBase
{
    [HttpGet("grades-consensus")]
    [ProducesResponseType(typeof(GradesConsensusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetGradesConsensus(string ticker, CancellationToken ct)
    {
        var result = await sender.Send(new GetGradesConsensusQuery(ticker), ct);
        if (!result.StockFound) return NotFound();
        return Ok(result.Data);
    }

    [HttpGet("price-target-consensus")]
    [ProducesResponseType(typeof(PriceTargetConsensusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPriceTargetConsensus(string ticker, CancellationToken ct)
    {
        var result = await sender.Send(new GetPriceTargetConsensusQuery(ticker), ct);
        if (!result.StockFound) return NotFound();
        return Ok(result.Data);
    }
}
