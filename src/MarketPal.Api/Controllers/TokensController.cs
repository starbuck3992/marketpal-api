using System.Security.Claims;
using MarketPal.Application.Tokens.Dtos;
using MarketPal.Application.Tokens.Queries.GetTokenBalance;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Authorize]
[Route("tokens")]
public class TokensController(ISender sender) : ControllerBase
{
    [HttpGet("balance")]
    [ProducesResponseType(typeof(TokenBalanceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetBalance(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new GetTokenBalanceQuery(userId), ct);
        if (result is null) return Unauthorized();

        return Ok(result);
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}
