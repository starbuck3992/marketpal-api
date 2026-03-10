using System.Security.Claims;
using MarketPal.Application.Auth.Commands.DiscordLogin;
using MarketPal.Application.Auth.Queries.GetCurrentUser;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Route("auth")]
public class AuthController(ISender sender, IConfiguration configuration) : ControllerBase
{
    [HttpPost("discord")]
    public async Task<IActionResult> DiscordLogin([FromBody] DiscordLoginRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new DiscordLoginCommand(request.Code, request.RedirectUri), ct);

        if (!result.Success)
            return StatusCode(403, new { error = result.Error });

        var cookieDomain = configuration["Jwt:CookieDomain"];
        var isProduction = !string.IsNullOrEmpty(cookieDomain) && cookieDomain != "localhost";

        Response.Cookies.Append("token", result.Token!, new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax,
            Domain = cookieDomain,
            Path = "/",
            MaxAge = TimeSpan.FromMinutes(int.Parse(configuration["Jwt:ExpirationMinutes"] ?? "10080"))
        });

        return Ok(result.User);
    }

    [Authorize]
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        var cookieDomain = configuration["Jwt:CookieDomain"];
        var isProduction = !string.IsNullOrEmpty(cookieDomain) && cookieDomain != "localhost";

        Response.Cookies.Append("token", "", new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax,
            Domain = cookieDomain,
            Path = "/",
            MaxAge = TimeSpan.Zero
        });

        return Ok();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser(CancellationToken ct)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var user = await sender.Send(new GetCurrentUserQuery(userId), ct);
        if (user is null) return NotFound();

        return Ok(user);
    }
}

public record DiscordLoginRequest(string Code, string RedirectUri);
