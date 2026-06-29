using MarketPal.Domain.Portfolio;

namespace MarketPal.Application.Common.Interfaces;

public interface IPortfolioRepository : IRepository<PortfolioHolding>
{
    /// <summary>All holdings for the user, with Stock (+ Quote) included, oldest first.</summary>
    Task<List<PortfolioHolding>> GetHoldingsAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Just the stock ids the user holds — for relevance filtering (earnings, etc.).</summary>
    Task<List<Guid>> GetHoldingStockIdsAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Which of the given stock ids the user already holds — for add dedupe.</summary>
    Task<HashSet<Guid>> GetExistingStockIdsAsync(Guid userId, List<Guid> stockIds, CancellationToken ct = default);

    void AddHoldings(List<PortfolioHolding> entities);

    Task<int> RemoveHoldingsAsync(Guid userId, List<Guid> stockIds, CancellationToken ct = default);
}
