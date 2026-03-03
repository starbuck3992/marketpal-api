using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Market;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class StockQuoteRepository : RepositoryBase<StockQuote>, IStockQuoteRepository
{
    public StockQuoteRepository(AppDbContext context) : base(context)
    {
    }
}