namespace MarketPal.Application.Common.Interfaces;

public interface IRepository<T>
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<T>> GetByIdsAsync(List<Guid> ids, CancellationToken ct = default);
    void Add(T entity);
    void Update(T entity);
    void AddRange(List<T> entities);
    void UpdateRange(List<T> entities);
    Task SaveChangesAsync(CancellationToken ct = default);
    void ClearChangeTracker();
}