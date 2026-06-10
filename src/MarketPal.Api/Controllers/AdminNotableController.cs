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
    public async Task<IActionResult> Seed(CancellationToken ct)
    {
        var result = await sender.Send(new SeedNotableInvestorsCommand(), ct);
        return Ok(new { result.Inserted, result.Updated });
    }
}
