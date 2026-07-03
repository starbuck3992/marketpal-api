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

    Task<(List<FilerHolding> Items, int Total)> GetSnapshotAsync(
        Guid filerId, int year, int quarter,
        Gridify.GridifyQuery query,
        Gridify.IGridifyMapper<FilerHolding> mapper,
        CancellationToken ct = default);

    Task<(List<FilerHolding> Items, int Total)> GetTransactionsAsync(
        Guid filerId,
        Gridify.GridifyQuery query,
        Gridify.IGridifyMapper<FilerHolding> mapper,
        CancellationToken ct = default);

    Task<List<(int Year, int Quarter)>> GetAvailableQuartersAsync(
        Guid filerId, CancellationToken ct = default);

    Task<(int Year, int Quarter)?> GetLatestQuarterForFilerAsync(
        Guid filerId, CancellationToken ct = default);

    Task<(int Year, int Quarter, int CommonCount, int OptionsCount)?> GetLatestQuarterStatsAsync(
        Guid filerId, CancellationToken ct = default);

    Task<(int Year, int Quarter)?> GetGloballyLatestQuarterAsync(CancellationToken ct = default);

    Task<List<FilerHolding>> GetByFilerAndStockAsync(
        Guid filerId, Guid stockId, CancellationToken ct = default);

    Task<List<FilerHolding>> GetForStockAsync(
        Guid? stockId, string ticker, int year, int quarter, CancellationToken ct = default);

    Task<List<(int Year, int Quarter, int HoldersCount, decimal TotalShares, decimal TotalValueUsd)>> GetOwnershipHistoryAsync(
        Guid? stockId, string ticker, CancellationToken ct = default);

    Task<int> CountByFilerAndTypeAsync(
        Guid filerId, int year, int quarter, string type, CancellationToken ct = default);
}
