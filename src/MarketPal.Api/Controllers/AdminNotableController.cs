using MarketPal.Api.Filters;
using MarketPal.Application.Notable.Commands.SeedNotableInvestors;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Route("admin/notable-investors")]
[ApiKeyAuth]
public class AdminNotableController(ISender sender) : ControllerBase
{
    [HttpPost("seed")]
    [ProducesResponseType(typeof(SeedNotableInvestorsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Seed(CancellationToken ct)
    {
        var result = await sender.Send(new SeedNotableInvestorsCommand(), ct);
        return Ok(new SeedNotableInvestorsResponse(result.Inserted, result.Updated));
    }
}

public record SeedNotableInvestorsResponse(int Inserted, int Updated);
