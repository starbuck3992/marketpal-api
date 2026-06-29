using System.Security.Claims;
using MarketPal.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace MarketPal.Api.Auth;

/// <summary>
/// Runs after a JWT is validated (wired as <c>JwtBearerEvents.OnTokenValidated</c>). Two jobs:
///
/// 1. <b>Reject orphaned tokens.</b> JWT validation is stateless — a token with a valid signature is
///    accepted even if its <c>sub</c> no longer maps to a user (account deleted, or the DB was
///    reseeded). Without this, a deleted user's token keeps working for the rest of its lifetime, and
///    such requests show up in Sentry tagged with a "user id" that doesn't exist. A missing user → 401.
///
/// 2. <b>Enrich the principal</b> with Email + Name claims. Sentry's built-in user factory maps
///    <see cref="ClaimTypes.Email"/> → user.email and <see cref="ClaimTypes.Name"/> → user.username,
///    so adding them here makes the Sentry user tag show email + username next to the id (which already
///    comes from <c>sub</c> → <see cref="ClaimTypes.NameIdentifier"/>).
///
/// Cost: one AsNoTracking projection query per authenticated request. (This does couple auth to DB
/// availability — acceptable here since virtually every endpoint hits the DB anyway.)
/// </summary>
public static class JwtUserEnrichment
{
    public static async Task OnTokenValidated(TokenValidatedContext context)
    {
        if (!Guid.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            context.Fail("Token has no valid user id.");
            return;
        }

        var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
        var info = await users.GetAuthInfoAsync(userId, context.HttpContext.RequestAborted);
        if (info is null)
        {
            // Orphaned token: valid signature but the user no longer exists.
            context.Fail("User no longer exists.");
            return;
        }

        var identity = (ClaimsIdentity)context.Principal!.Identity!;
        if (!string.IsNullOrEmpty(info.Email) && identity.FindFirst(ClaimTypes.Email) is null)
            identity.AddClaim(new Claim(ClaimTypes.Email, info.Email));
        if (identity.FindFirst(ClaimTypes.Name) is null)
            identity.AddClaim(new Claim(ClaimTypes.Name, info.Username));
    }
}
