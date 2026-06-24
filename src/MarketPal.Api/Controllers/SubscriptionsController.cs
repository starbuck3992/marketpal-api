using System.Security.Claims;
using MarketPal.Application.Subscriptions.Commands.CreateCheckoutSession;
using MarketPal.Application.Subscriptions.Commands.CreatePortalSession;
using MarketPal.Application.Subscriptions.Commands.HandleStripeWebhook;
using MarketPal.Domain.Billing;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketPal.Api.Controllers;

[ApiController]
[Route("subscriptions")]
public class SubscriptionsController(ISender sender) : ControllerBase
{
    [Authorize]
    [HttpPost("checkout")]
    [ProducesResponseType(typeof(CheckoutSessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateCheckout([FromBody] CreateCheckoutRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        if (!Enum.TryParse<SubscriptionPlan>(body.Plan, ignoreCase: true, out var plan))
            return BadRequest("Plan must be Tier1, Tier2, or Tier3.");

        if (string.IsNullOrWhiteSpace(body.SuccessUrl) || string.IsNullOrWhiteSpace(body.CancelUrl))
            return BadRequest("successUrl and cancelUrl are required.");

        var result = await sender.Send(
            new CreateCheckoutSessionCommand(userId, plan, body.SuccessUrl, body.CancelUrl), ct);

        return result.Outcome switch
        {
            CreateCheckoutSessionOutcome.Created => Ok(new CheckoutSessionResponse(result.Url)),
            CreateCheckoutSessionOutcome.UserNotFound => Unauthorized(),
            CreateCheckoutSessionOutcome.AlreadySubscribed => Conflict("You already have an active subscription."),
            CreateCheckoutSessionOutcome.PlanAlreadyEntitled => Conflict("You're already on Tier1 via Patreon. Choose Tier2 or Tier3."),
            _ => StatusCode(500)
        };
    }

    [Authorize]
    [HttpPost("portal")]
    [ProducesResponseType(typeof(PortalSessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreatePortal([FromBody] CreatePortalRequest body, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        if (string.IsNullOrWhiteSpace(body.ReturnUrl))
            return BadRequest("returnUrl is required.");

        var result = await sender.Send(new CreatePortalSessionCommand(userId, body.ReturnUrl), ct);

        return result.Outcome switch
        {
            CreatePortalSessionOutcome.Created => Ok(new PortalSessionResponse(result.Url)),
            CreatePortalSessionOutcome.UserNotFound => Unauthorized(),
            CreatePortalSessionOutcome.NoSubscription => NotFound("No subscription to manage."),
            _ => StatusCode(500)
        };
    }

    [AllowAnonymous]
    [HttpPost("webhook")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Webhook(CancellationToken ct)
    {
        // Read the raw body — signature verification is over the original bytes,
        // so any deserialization the framework would do here would break it.
        Request.EnableBuffering();
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(ct);

        var signature = Request.Headers["Stripe-Signature"].ToString();
        if (string.IsNullOrEmpty(signature))
            return BadRequest("Missing Stripe-Signature header.");

        var result = await sender.Send(new HandleStripeWebhookCommand(payload, signature), ct);

        return result.Outcome switch
        {
            HandleStripeWebhookOutcome.Processed => Ok(),
            HandleStripeWebhookOutcome.Duplicate => Ok(),       // already seen — Stripe stop retrying
            HandleStripeWebhookOutcome.Ignored => Ok(),         // event type we don't care about
            HandleStripeWebhookOutcome.InvalidSignature => BadRequest(),
            _ => StatusCode(500)
        };
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out userId);
    }
}

public record CreateCheckoutRequest(string Plan, string SuccessUrl, string CancelUrl);
public record CreatePortalRequest(string ReturnUrl);

public record CheckoutSessionResponse(string? Url);
public record PortalSessionResponse(string? Url);
