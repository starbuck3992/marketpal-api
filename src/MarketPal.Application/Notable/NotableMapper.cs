using MarketPal.Application.Notable.Dtos;
using MarketPal.Domain.Notable;

namespace MarketPal.Application.Notable;

internal static class NotableMapper
{
    public static PositionDto ToPositionDto(InvestorPortfolio source)
    {
        return new PositionDto(
            source.StockId,
            source.Symbol,
            source.NameOfIssuer,
            source.Shares,
            source.ValueUsd,
            source.WeightPct,
            source.ChangeQoQPct,
            source.IsNew,
            source.IsSoldOut,
            source.FirstAddedQuarter
        );
    }

    public static SectorDto ToSectorDto(InvestorSector source)
    {
        return new SectorDto(
            source.IndustryTitle,
            source.IndustryTitleCs,
            source.Weight,
            source.LastWeight,
            source.ChangeInWeight,
            source.Performance
        );
    }

    public static InvestorPerformanceDto ToPerformanceDto(InvestorPerformance source)
    {
        return new InvestorPerformanceDto(
            source.PortfolioSize,
            source.PositionsCount,
            source.AverageHoldingPeriodQuarters,
            source.Turnover,
            source.Performance1Year,
            source.Performance3Year,
            source.Performance5Year,
            source.PerformanceSinceInception,
            source.PerfVsSpy1Year,
            source.PerfVsSpy3Year,
            source.PerfVsSpy5Year,
            source.PerfVsSpySinceInception,
            source.LastFilingDate,
            source.LastQuarter
        );
    }
}
