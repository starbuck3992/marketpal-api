using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Billing;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class StripeWebhookEventRepository : RepositoryBase<StripeWebhookEvent>, IStripeWebhookEventRepository
{
    private readonly AppDbContext _context;

    public StripeWebhookEventRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public Task<bool> ExistsByStripeEventIdAsync(string stripeEventId, CancellationToken ct = default)
    {
        return _context.StripeWebhookEvents
            .AsNoTracking()
            .AnyAsync(e => e.StripeEventId == stripeEventId, ct);
    }
}
