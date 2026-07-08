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

    /// <summary>
    /// A filer's holdings of a stock across quarters, matched by symbol OR the linked
    /// stock's ticker — so unlinked holdings (StockId null, e.g. import didn't resolve
    /// the symbol) still resolve. Includes the linked Stock + Quote when present.
    /// </summary>
    Task<List<FilerHolding>> GetByFilerAndTickerAsync(
        Guid filerId, string ticker, CancellationToken ct = default);

    /// <summary>
    /// All quarters of one holding by its immutable CUSIP — resolves even for unlinked or
    /// symbol-less holdings (StockId null), which ticker/symbol lookup can't. Includes the
    /// linked Stock + Quote when present. Powers the holding-detail accordion.
    /// </summary>
    Task<List<FilerHolding>> GetByFilerAndCusipAsync(
        Guid filerId, string cusip, CancellationToken ct = default);

    Task<List<FilerHolding>> GetForStockAsync(
        Guid? stockId, string ticker, int year, int quarter, CancellationToken ct = default);

    Task<List<(int Year, int Quarter, int HoldersCount, decimal TotalShares, decimal TotalValueUsd)>> GetOwnershipHistoryAsync(
        Guid? stockId, string ticker, CancellationToken ct = default);

    Task<int> CountByFilerAndTypeAsync(
        Guid filerId, int year, int quarter, string type, CancellationToken ct = default);

    /// <summary>Portfolio total value per (filer, quarter), sold-out rows excluded. One batched query for a page of filers.</summary>
    Task<List<(Guid FilerId, int Year, int Quarter, decimal TotalValueUsd)>> GetQuarterValueSumsAsync(
        IReadOnlyCollection<Guid> filerIds, CancellationToken ct = default);

    /// <summary>Top-N holdings by weight in each filer's latest quarter. One batched query for a page of filers.</summary>
    Task<List<FilerTopPositionRow>> GetTopPositionsAsync(
        IReadOnlyCollection<Guid> filerIds, int topN, CancellationToken ct = default);

    /// <summary>Distinct symbols held by active+featured filers in the given quarter (sold-out excluded), most-held-by-value first — so a capped pre-warm covers the stocks users actually open.</summary>
    Task<List<string>> GetDistinctSymbolsForQuarterAsync(int year, int quarter, CancellationToken ct = default);
}

public record FilerTopPositionRow(
    Guid FilerId,
    string? Ticker,
    string NameOfIssuer,
    string? LogoUrl,
    decimal WeightPct);
