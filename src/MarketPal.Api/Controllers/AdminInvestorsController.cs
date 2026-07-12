using MarketPal.Api.Filters;
using MarketPal.Application.DataImport.Commands.CheckNewFilings;
using MarketPal.Application.Investors.Commands.EnrichPersonPhotos;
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

    /// <summary>
    /// Best-effort fill investor portraits from Wikipedia lead images. Skips persons
    /// that already have a photo unless force=true; review NoMatchSlugs in the result.
    /// </summary>
    [HttpPost("enrich-photos")]
    public async Task<IActionResult> EnrichPhotos([FromQuery] bool? force, CancellationToken ct)
    {
        var result = await sender.Send(new EnrichPersonPhotosCommand(force ?? false), ct);
        return Ok(result);
    }

    /// <summary>
    /// Scan FMP's latest-13F feed for new filings by the curated filers; records them and
    /// (unless <paramref name="sync"/> is false) resyncs each affected filer's newest quarters.
    /// </summary>
    [HttpPost("check-filings")]
    public async Task<IActionResult> CheckFilings(
        [FromQuery] int? lookbackDays,
        [FromQuery] int? maxPages,
        [FromQuery] bool? sync,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new CheckNewFilingsCommand(lookbackDays ?? 7, maxPages ?? 20, sync ?? true), ct);
        return Ok(result);
    }
}
