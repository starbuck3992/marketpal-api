using System.Security.Claims;
using MarketPal.Application.Portfolio.Commands.AddStocksToPortfolio;
using MarketPal.Application.Portfolio.Commands.RemoveStocksFromPortfolio;
using MarketPal.Application.Portfolio.Dtos;
using MarketPal.Application.Portfolio.Queries.GetPortfolio;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Authorize]
[Route("portfolio")]
public class PortfolioController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<PortfolioHoldingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetPortfolioQuery(userId), ct);
        return Ok(result);
    }

    [HttpPost("stocks")]
    [ProducesResponseType(typeof(AddStocksToPortfolioResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> AddStocks([FromBody] PortfolioTickersRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new AddStocksToPortfolioCommand(userId, body.Tickers ?? []), ct);

        return Ok(new AddStocksToPortfolioResponse(result.AddedCount, result.NotFoundTickers));
    }

    [HttpDelete("stocks")]
    [ProducesResponseType(typeof(RemoveStocksFromPortfolioResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RemoveStocks([FromBody] PortfolioTickersRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new RemoveStocksFromPortfolioCommand(userId, body.Tickers ?? []), ct);

        return Ok(new RemoveStocksFromPortfolioResponse(result.RemovedCount));
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}

public record PortfolioTickersRequest(List<string>? Tickers);

public record AddStocksToPortfolioResponse(int AddedCount, List<string> NotFoundTickers);

public record RemoveStocksFromPortfolioResponse(int RemovedCount);
