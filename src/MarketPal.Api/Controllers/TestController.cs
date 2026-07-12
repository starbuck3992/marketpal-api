using MarketPal.Api.Conventions;
using MarketPal.Application.DataImport.Commands.ImportSp500HistoricalPrices;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

/// <summary>
/// Dev-only diagnostic/test endpoints. Mapped only in the Development environment
/// (see DevelopmentOnlyControllerConvention) — never routed in staging/production, so it carries
/// no auth. Handy for triggering jobs against the dev DB via the API (which points at marketpal-dev).
/// </summary>
[ApiController]
[Route("test")]
[DevelopmentOnly]
public class TestController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Runs the S&amp;P 500 (^SP500TR) historical-price backfill against the current DB. High-water-mark:
    /// ~10 years on an empty table, incremental thereafter. Idempotent. Returns fetched/inserted counts.
    /// </summary>
    [HttpPost("backfill-sp500")]
    [ProducesResponseType(typeof(ImportSp500HistoricalPricesResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> BackfillSp500(CancellationToken ct)
    {
        var result = await sender.Send(new ImportSp500HistoricalPricesCommand(), ct);
        return Ok(result);
    }
}
