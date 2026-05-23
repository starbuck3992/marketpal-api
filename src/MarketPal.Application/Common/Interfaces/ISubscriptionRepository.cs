using MarketPal.Domain.Billing;

namespace MarketPal.Application.Common.Interfaces;

public interface ISubscriptionRepository : IRepository<Subscription>
{
    Task<Subscription?> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<Subscription?> GetByStripeSubscriptionIdAsync(string stripeSubscriptionId, CancellationToken ct = default);

    /// <summary>
    /// Bulk load subscriptions for many users in one query. Used by the renewal job to
    /// avoid N+1 when resolving effective plans for everyone due for a grant.
    /// </summary>
    Task<Dictionary<Guid, Subscription>> GetByUserIdsAsync(List<Guid> userIds, CancellationToken ct = default);
}
