using MediatR;

namespace MarketPal.Application.Subscriptions.Commands.HandleStripeWebhook;

public record HandleStripeWebhookCommand(
    string Payload,
    string Signature) : IRequest<HandleStripeWebhookResult>;

public enum HandleStripeWebhookOutcome
{
    Processed,
    Duplicate,
    Ignored,
    InvalidSignature
}

public record HandleStripeWebhookResult(HandleStripeWebhookOutcome Outcome);
