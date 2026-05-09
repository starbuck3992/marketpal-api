using MarketPal.Domain.Billing;

namespace MarketPal.Application.Common.Interfaces;

public interface IStripeWebhookEventRepository : IRepository<StripeWebhookEvent>
{
    Task<bool> ExistsByStripeEventIdAsync(string stripeEventId, CancellationToken ct = default);
}
