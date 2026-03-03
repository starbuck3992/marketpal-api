using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Market;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class CompanyProfileRepository : RepositoryBase<CompanyProfile>, ICompanyProfileRepository
{
    public CompanyProfileRepository(AppDbContext context) : base(context)
    {
    }
}