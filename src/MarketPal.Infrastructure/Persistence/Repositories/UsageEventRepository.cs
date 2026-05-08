using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Usage;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class UsageEventRepository : RepositoryBase<UsageEvent>, IUsageEventRepository
{
    public UsageEventRepository(AppDbContext context) : base(context)
    {
    }
}
