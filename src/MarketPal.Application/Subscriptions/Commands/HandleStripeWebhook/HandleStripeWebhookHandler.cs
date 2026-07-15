using MarketPal.Application.Alerts;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models.Stripe;
using MarketPal.Application.Common.Settings;
using MarketPal.Domain.Auth;
using MarketPal.Domain.Billing;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MarketPal.Application.Subscriptions.Commands.HandleStripeWebhook;

public class HandleStripeWebhookHandler(
    IStripeService stripeService,
    IStripeWebhookEventRepository eventRepository,
    ISubscriptionRepository subscriptionRepository,
    IUserRepository userRepository,
    IAlertLimitService alertLimitService,
    IOptions<StripeOptions> stripeOptions,
    ILogger<HandleStripeWebhookHandler> logger)
    : IRequestHandler<HandleStripeWebhookCommand, HandleStripeWebhookResult>
{
    private readonly StripeOptions _stripeOptions = stripeOptions.Value;

    public async Task<HandleStripeWebhookResult> Handle(HandleStripeWebhookCommand cmd, CancellationToken ct)
    {
        var evt = stripeService.ParseWebhookEvent(cmd.Payload, cmd.Signature);
        if (evt is null)
            return new HandleStripeWebhookResult(HandleStripeWebhookOutcome.InvalidSignature);

        if (await eventRepository.ExistsByStripeEventIdAsync(evt.EventId, ct))
            return new HandleStripeWebhookResult(HandleStripeWebhookOutcome.Duplicate);

        var eventRow = new StripeWebhookEvent
        {
            Id = Guid.NewGuid(),
            StripeEventId = evt.EventId,
            EventType = evt.EventType,
            Payload = evt.RawJson,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        eventRepository.Add(eventRow);

        try
        {
            var outcome = evt.EventType switch
            {
                "checkout.session.completed" => await HandleCheckoutCompleted(evt.CheckoutSession!, ct),
                "customer.subscription.created" => await HandleSubscriptionUpsert(evt.Subscription!, ct),
                "customer.subscription.updated" => await HandleSubscriptionUpsert(evt.Subscription!, ct),
                "customer.subscription.deleted" => await HandleSubscriptionDeleted(evt.Subscription!, ct),
                "invoice.paid" => HandleStripeWebhookOutcome.Ignored,
                _ => HandleStripeWebhookOutcome.Ignored
            };

            eventRow.ProcessedAt = DateTime.UtcNow;
            eventRow.UpdatedAt = DateTime.UtcNow;
            await eventRepository.SaveChangesAsync(ct);

            return new HandleStripeWebhookResult(outcome);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process Stripe webhook event {EventId} ({EventType})",
                evt.EventId, evt.EventType);

            eventRow.ProcessingError = ex.ToString();
            eventRow.UpdatedAt = DateTime.UtcNow;
            await eventRepository.SaveChangesAsync(ct);
            throw;
        }
    }

    private async Task<HandleStripeWebhookOutcome> HandleCheckoutCompleted(
        StripeCheckoutSessionData session,
        CancellationToken ct)
    {
        if (session.UserId is null || session.SubscriptionId is null || session.CustomerId is null)
        {
            logger.LogWarning("checkout.session.completed missing required fields: {@Session}", session);
            return HandleStripeWebhookOutcome.Ignored;
        }

        var user = await userRepository.GetByIdAsync(session.UserId.Value, ct);
        if (user is null)
        {
            logger.LogWarning("checkout.session.completed for unknown user {UserId}", session.UserId);
            return HandleStripeWebhookOutcome.Ignored;
        }

        // Stripe Checkout doesn't include the line items / price in the event itself —
        // fetch the full subscription to get price, status, period.
        var subData = await stripeService.GetSubscriptionAsync(session.SubscriptionId, ct);

        if (!TryGetPlanFromPriceId(subData.PriceId, out var plan))
        {
            logger.LogWarning("checkout.session.completed for unknown price id {PriceId}", subData.PriceId);
            return HandleStripeWebhookOutcome.Ignored;
        }

        var existing = await subscriptionRepository.GetByStripeSubscriptionIdAsync(subData.SubscriptionId, ct);
        if (existing is null)
        {
            subscriptionRepository.Add(new Subscription
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Plan = plan,
                StripeCustomerId = subData.CustomerId,
                StripeSubscriptionId = subData.SubscriptionId,
                StripePriceId = subData.PriceId,
                Status = MapStatus(subData),
                CurrentPeriodEnd = subData.CurrentPeriodEnd,
                CancelAt = subData.CancelAt,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            UpdateSubscription(existing, plan, subData);
            subscriptionRepository.Update(existing);
        }

        // Initial token grant on first checkout. Renewals on subsequent billing cycles
        // come through customer.subscription.updated; if that ever fails, the daily
        // renewal job picks the user up.
        EntitlementGrants.GrantStripe(user, plan, _stripeOptions, subData.CurrentPeriodEnd);
        userRepository.Update(user);

        return HandleStripeWebhookOutcome.Processed;
    }

    private async Task<HandleStripeWebhookOutcome> HandleSubscriptionUpsert(
        StripeSubscriptionData subData,
        CancellationToken ct)
    {
        var existing = await subscriptionRepository.GetByStripeSubscriptionIdAsync(subData.SubscriptionId, ct);
        if (existing is null)
        {
            // Race: subscription event arrived before checkout.session.completed processed.
            // Skip — checkout handler will create the row, and a follow-up updated event will sync state.
            logger.LogInformation(
                "Subscription {SubId} update arrived before checkout completion — skipping",
                subData.SubscriptionId);
            return HandleStripeWebhookOutcome.Ignored;
        }

        if (!TryGetPlanFromPriceId(subData.PriceId, out var plan))
        {
            logger.LogWarning("Subscription update for unknown price id {PriceId}", subData.PriceId);
            return HandleStripeWebhookOutcome.Ignored;
        }

        UpdateSubscription(existing, plan, subData);
        subscriptionRepository.Update(existing);

        // Reset the token balance to the (possibly new) tier's amount. Simple "always
        // overwrite" rule for now — runs on every subscription.updated, including
        // plan-switch events and cancel/resume toggles.
        var user = await userRepository.GetByIdAsync(existing.UserId, ct);
        if (user is not null)
        {
            EntitlementGrants.GrantStripe(user, plan, _stripeOptions, subData.CurrentPeriodEnd);
            userRepository.Update(user);

            // Reconcile the enabled-alert limit against the STATUS-AWARE effective plan (existing now
            // carries the new status). A lapse to a non-entitled status (unpaid/canceled/incomplete)
            // arrives as an update, not a delete, and must drop the limit — the raw price tier would not.
            await alertLimitService.ReconcileEnabledAsync(
                existing.UserId, EffectivePlanResolver.Resolve(user, existing), ct);
        }

        return HandleStripeWebhookOutcome.Processed;
    }

    private async Task<HandleStripeWebhookOutcome> HandleSubscriptionDeleted(
        StripeSubscriptionData subData,
        CancellationToken ct)
    {
        var existing = await subscriptionRepository.GetByStripeSubscriptionIdAsync(subData.SubscriptionId, ct);
        if (existing is null) return HandleStripeWebhookOutcome.Ignored;

        existing.Status = SubscriptionStatus.Canceled;
        existing.CancelAt = null;
        existing.UpdatedAt = DateTime.UtcNow;
        subscriptionRepository.Update(existing);

        // Revoke Stripe entitlement. If the user is still a Patreon member, fall back
        // to Patreon's Tier1 grant immediately so they don't have a gap. Otherwise, zero
        // out tokens — we don't let users keep their balance after a period ends.
        var user = await userRepository.GetByIdAsync(existing.UserId, ct);
        if (user is not null && user.EntitlementSource == EntitlementSource.Stripe)
        {
            if (user.PatreonMember)
                EntitlementGrants.GrantPatreon(user, _stripeOptions);
            else
                EntitlementGrants.RevokeAll(user);

            userRepository.Update(user);
        }

        // After cancellation the effective plan drops to Patreon-Tier1 (if still Patreon) or no-sub —
        // reconcile the enabled-alert limit down.
        if (user is not null)
        {
            var newPlan = user.PatreonMember ? SubscriptionPlan.Tier1 : (SubscriptionPlan?)null;
            await alertLimitService.ReconcileEnabledAsync(existing.UserId, newPlan, ct);
        }

        return HandleStripeWebhookOutcome.Processed;
    }

    private static void UpdateSubscription(Subscription existing, SubscriptionPlan plan, StripeSubscriptionData subData)
    {
        existing.Plan = plan;
        existing.StripePriceId = subData.PriceId;
        existing.StripeCustomerId = subData.CustomerId;
        existing.Status = MapStatus(subData);
        existing.CurrentPeriodEnd = subData.CurrentPeriodEnd;
        existing.CancelAt = subData.CancelAt;
        existing.UpdatedAt = DateTime.UtcNow;
    }

    private static SubscriptionStatus MapStatus(StripeSubscriptionData sub) => sub.Status switch
    {
        "active" when sub.CancelAt is not null => SubscriptionStatus.Canceling,
        "active" => SubscriptionStatus.Active,
        "trialing" => SubscriptionStatus.Active,
        "past_due" => SubscriptionStatus.PastDue,
        "canceled" => SubscriptionStatus.Canceled,
        "unpaid" => SubscriptionStatus.Unpaid,
        "incomplete" => SubscriptionStatus.Incomplete,
        "incomplete_expired" => SubscriptionStatus.Canceled,
        _ => SubscriptionStatus.Incomplete
    };

    private bool TryGetPlanFromPriceId(string priceId, out SubscriptionPlan plan)
    {
        foreach (var (p, config) in _stripeOptions.Tiers)
        {
            if (config.PriceId == priceId)
            {
                plan = p;
                return true;
            }
        }
        plan = default;
        return false;
    }
}
