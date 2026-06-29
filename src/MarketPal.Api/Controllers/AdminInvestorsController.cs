using MarketPal.Api.Filters;
using MarketPal.Application.DataImport.Commands.ImportFilerSnapshots;
using MarketPal.Application.DataImport.Commands.SyncFilersList;
using MarketPal.Application.Investors.Commands.SeedFeaturedPersons;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Route("admin/investors")]
[ApiKeyAuth]
public class AdminInvestorsController(ISender sender) : ControllerBase
{
    [HttpPost("sync-list")]
    public async Task<IActionResult> SyncList(CancellationToken ct)
    {
        var result = await sender.Send(new SyncFilersListCommand(), ct);
        return Ok(result);
    }

    [HttpPost("sync")]
    public async Task<IActionResult> Sync(
        [FromQuery] string cik,
        [FromQuery] int? maxQuarters,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(cik))
            return BadRequest("cik query param is required");

        var result = await sender.Send(new ImportFilerSnapshotsCommand(cik, maxQuarters ?? 8), ct);
        return Ok(result);
    }

    [HttpPost("seed-featured-persons")]
    public async Task<IActionResult> SeedFeaturedPersons(CancellationToken ct)
    {
        var result = await sender.Send(new SeedFeaturedPersonsCommand(), ct);
        return Ok(result);
    }
}
