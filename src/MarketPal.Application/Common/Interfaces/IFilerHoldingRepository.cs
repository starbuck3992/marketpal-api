using MarketPal.Domain.Investors;

namespace MarketPal.Application.Common.Interfaces;

public interface IFilerHoldingRepository : IRepository<FilerHolding>
{
    Task<Dictionary<(string Cusip, string PutCallShare), (Guid Id, DateTime CreatedAt)>> GetExistingKeyMapAsync(
        Guid filerId, int year, int quarter, CancellationToken ct = default);

    Task<int> MarkMissingAsSoldOutAsync(
        Guid filerId, int year, int quarter,
        IReadOnlyCollection<(string Cusip, string PutCallShare)> keptKeys,
        CancellationToken ct = default);
}
