using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Billing;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class SubscriptionRepository : RepositoryBase<Subscription>, ISubscriptionRepository
{
    private readonly AppDbContext _context;

    public SubscriptionRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public Task<Subscription?> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
    {
        return _context.Subscriptions.SingleOrDefaultAsync(s => s.UserId == userId, ct);
    }

    public Task<Subscription?> GetByStripeSubscriptionIdAsync(string stripeSubscriptionId, CancellationToken ct = default)
    {
        return _context.Subscriptions
            .SingleOrDefaultAsync(s => s.StripeSubscriptionId == stripeSubscriptionId, ct);
    }
}
