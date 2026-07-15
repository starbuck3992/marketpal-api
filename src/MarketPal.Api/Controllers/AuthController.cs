using System.Security.Claims;
using MarketPal.Application.Auth.Dtos;
using MarketPal.Application.Auth.Commands.ChangePassword;
using MarketPal.Application.Auth.Commands.DeleteAccount;
using MarketPal.Application.Auth.Commands.DiscordLogin;
using MarketPal.Application.Auth.Commands.EmailLogin;
using MarketPal.Application.Auth.Commands.LinkDiscord;
using MarketPal.Application.Auth.Commands.LinkEmail;
using MarketPal.Application.Auth.Commands.RegisterEmail;
using MarketPal.Application.Auth.Commands.UpdateUserLanguage;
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
    [ProducesResponseType(typeof(AuthResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DiscordLogin([FromBody] DiscordLoginRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new DiscordLoginCommand(request.Code, request.RedirectUri), ct);

        if (!result.Success)
            return StatusCode(403, new { error = result.Error });

        SetAuthCookie(result.Token!);
        return Ok(result.User);
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterEmailRequest request, CancellationToken ct)
    {
        var result = await sender.Send(
            new RegisterEmailCommand(request.Email, request.Password, request.Username), ct);

        return result.Outcome switch
        {
            RegisterEmailOutcome.Created => Created(),
            RegisterEmailOutcome.InvalidEmail => BadRequest("Email is not valid."),
            RegisterEmailOutcome.WeakPassword => BadRequest("Password must be at least 8 characters and contain a letter and a digit."),
            RegisterEmailOutcome.InvalidUsername => BadRequest("Username must be 3-32 characters: letters, digits, or underscores."),
            RegisterEmailOutcome.EmailAlreadyUsed => Conflict("Email is already in use."),
            _ => StatusCode(500)
        };

        IActionResult Created()
        {
            SetAuthCookie(result.Token!);
            return Ok(result.User);
        }
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] EmailLoginRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new EmailLoginCommand(request.Email, request.Password), ct);

        if (result.Outcome != EmailLoginOutcome.Success)
            return Unauthorized(new { error = "Invalid email or password." });

        SetAuthCookie(result.Token!);
        return Ok(result.User);
    }

    [Authorize]
    [HttpPost("change-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(
            new ChangePasswordCommand(userId, request.CurrentPassword, request.NewPassword), ct);

        return result.Outcome switch
        {
            ChangePasswordOutcome.Success => NoContent(),
            ChangePasswordOutcome.UserNotFound => Unauthorized(),
            ChangePasswordOutcome.NoPasswordSet => BadRequest("This account has no password to change."),
            ChangePasswordOutcome.WrongCurrentPassword => BadRequest("Current password is incorrect."),
            ChangePasswordOutcome.WeakNewPassword => BadRequest("New password must be at least 8 characters and contain a letter and a digit."),
            _ => StatusCode(500)
        };
    }

    /// <summary>
    /// Adds an email + password login to the current account (for a Discord-only user). The email
    /// must be free — we don't merge accounts, so a taken email is a 409.
    /// </summary>
    [Authorize]
    [HttpPost("link/email")]
    [ProducesResponseType(typeof(AuthResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> LinkEmail([FromBody] LinkEmailRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new LinkEmailCommand(userId, request.Email, request.Password), ct);

        return result.Outcome switch
        {
            LinkEmailOutcome.Linked => Linked(),
            LinkEmailOutcome.UserNotFound => Unauthorized(),
            LinkEmailOutcome.AlreadyHasEmail => Conflict("This account already has an email login."),
            LinkEmailOutcome.InvalidEmail => BadRequest("Email is not valid."),
            LinkEmailOutcome.WeakPassword => BadRequest("Password must be at least 8 characters and contain a letter and a digit."),
            LinkEmailOutcome.EmailAlreadyUsed => Conflict("Email is already in use."),
            _ => StatusCode(500)
        };

        IActionResult Linked()
        {
            SetAuthCookie(result.Token!);
            return Ok(result.User);
        }
    }

    /// <summary>
    /// Links a Discord account to the current account (for an email-only user) via the same OAuth
    /// code flow as login. A Discord identity already in use is a 409.
    /// </summary>
    [Authorize]
    [HttpPost("link/discord")]
    [ProducesResponseType(typeof(AuthResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> LinkDiscord([FromBody] LinkDiscordRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new LinkDiscordCommand(userId, request.Code, request.RedirectUri), ct);

        return result.Outcome switch
        {
            LinkDiscordOutcome.Linked => Linked(),
            LinkDiscordOutcome.UserNotFound => Unauthorized(),
            LinkDiscordOutcome.AlreadyHasDiscord => Conflict("This account already has Discord linked."),
            LinkDiscordOutcome.DiscordAlreadyUsed => Conflict("This Discord account is already linked to another user."),
            _ => StatusCode(500)
        };

        IActionResult Linked()
        {
            SetAuthCookie(result.Token!);
            return Ok(result.User);
        }
    }

    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Logout()
    {
        ClearAuthCookie();
        return Ok();
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(CurrentUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurrentUser(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var user = await sender.Send(new GetCurrentUserQuery(userId), ct);
        if (user is null) return NotFound();

        return Ok(user);
    }

    /// <summary>
    /// Deletes the current account by anonymizing it (scrambles identifiers, clears password,
    /// revokes entitlement). Blocked with 409 while a subscription is still active — cancel it first.
    /// </summary>
    [Authorize]
    [HttpDelete("me")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteAccount(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new DeleteAccountCommand(userId), ct);

        return result.Outcome switch
        {
            DeleteAccountOutcome.Deleted => Deleted(),
            DeleteAccountOutcome.UserNotFound => Unauthorized(),
            DeleteAccountOutcome.ActiveSubscription =>
                Conflict("Cancel your active subscription before deleting your account."),
            _ => StatusCode(500)
        };

        IActionResult Deleted()
        {
            ClearAuthCookie();
            return NoContent();
        }
    }

    [Authorize]
    [HttpPut("language")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateLanguage([FromBody] UpdateLanguageRequest request, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await sender.Send(new UpdateUserLanguageCommand(userId, request.Language), ct);

        return result.Outcome switch
        {
            UpdateUserLanguageOutcome.Updated => NoContent(),
            UpdateUserLanguageOutcome.InvalidLanguage => BadRequest("Unsupported language. Use \"en\" or \"cs\"."),
            UpdateUserLanguageOutcome.UserNotFound => Unauthorized(),
            _ => StatusCode(500)
        };
    }

    private bool TryGetUserId(out Guid userId)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userIdClaim, out userId);
    }

    private void SetAuthCookie(string token)
    {
        var cookieDomain = configuration["Jwt:CookieDomain"];
        var isProduction = !string.IsNullOrEmpty(cookieDomain) && cookieDomain != "localhost";

        Response.Cookies.Append("token", token, new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax,
            Domain = cookieDomain,
            Path = "/",
            MaxAge = TimeSpan.FromMinutes(int.Parse(configuration["Jwt:ExpirationMinutes"] ?? "10080"))
        });
    }

    private void ClearAuthCookie()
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
    }
}

public record DiscordLoginRequest(string Code, string RedirectUri);
public record RegisterEmailRequest(string Email, string Password, string Username);
public record EmailLoginRequest(string Email, string Password);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public record LinkEmailRequest(string Email, string Password);
public record LinkDiscordRequest(string Code, string RedirectUri);
public record UpdateLanguageRequest(string Language);
