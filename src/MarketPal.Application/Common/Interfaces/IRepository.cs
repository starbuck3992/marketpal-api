namespace MarketPal.Application.Common.Interfaces;

public interface IRepository<T>
{
    Task<List<T>> GetByIdsAsync(List<Guid> ids, CancellationToken ct = default);
    void AddRange(List<T> stocks);
    void UpdateRange(List<T> stocks);
    Task SaveChangesAsync(CancellationToken ct = default);
}