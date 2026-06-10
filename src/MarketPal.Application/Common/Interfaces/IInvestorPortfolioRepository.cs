using MarketPal.Domain.Notable;

namespace MarketPal.Application.Common.Interfaces;

public interface IInvestorPortfolioRepository : IRepository<InvestorPortfolio>
{
    // Returns TRACKED entities so callers can mutate fields and SaveChanges picks them up.
    Task<List<InvestorPortfolio>> GetByInvestorAndQuarterAsync(
        Guid notableInvestorId, int year, int quarter, CancellationToken ct = default);

    // NO-TRACKING — positions for a specific (investor, year, quarter) snapshot.
    Task<List<InvestorPortfolio>> GetSnapshotAsync(
        Guid notableInvestorId, int year, int quarter, CancellationToken ct = default);

    // NO-TRACKING — distinct (year, quarter) values for which we have any positions for this investor.
    Task<List<(int Year, int Quarter)>> GetAvailableQuartersAsync(
        Guid notableInvestorId, CancellationToken ct = default);

    // NO-TRACKING — the most recent (year, quarter) we have positions for, for this investor.
    Task<(int Year, int Quarter)?> GetLatestQuarterForInvestorAsync(
        Guid notableInvestorId, CancellationToken ct = default);

    // NO-TRACKING — the most recent (year, quarter) across all active+public investors.
    Task<(int Year, int Quarter)?> GetGloballyLatestQuarterAsync(
        CancellationToken ct = default);

    // NO-TRACKING — positions for a given stock in a given quarter, with the NotableInvestor included.
    Task<List<InvestorPortfolio>> GetForStockAsync(
        Guid? stockId, string ticker, int year, int quarter, CancellationToken ct = default);
}
