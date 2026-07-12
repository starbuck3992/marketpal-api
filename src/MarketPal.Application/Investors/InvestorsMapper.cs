using MarketPal.Application.Common.Models;
using MarketPal.Application.Investors.Dtos;
using MarketPal.Domain.Investors;

namespace MarketPal.Application.Investors;

internal static class InvestorsMapper
{
    public static string FormatQuarterLabel(int year, int quarter) => $"Q{quarter} {year}";

    public static QuarterDto ToQuarterDto(int year, int quarter) =>
        new(year, quarter, FormatQuarterLabel(year, quarter));

    public static PerformanceDto ToPerformanceDto(FilerPerformance? p)
    {
        if (p is null)
            return new PerformanceDto(
                null, null, null, null,
                null, null, null, null,
                null, null, null, null,
                null, null);
        return new PerformanceDto(
            p.MarketValue, p.PositionsCount, p.AverageHoldingPeriodQuarters, p.Turnover,
            p.Performance1Year, p.Performance3Year, p.Performance5Year, p.PerformanceSinceInception,
            p.PerfVsSpy1Year, p.PerfVsSpy3Year, p.PerfVsSpy5Year, p.PerfVsSpySinceInception,
            p.LastFilingDate, p.LastQuarter);
    }

    public static InvestorRefDto ToRefDto(Filer filer, Person? person) =>
        new(
            Slug: person?.Slug ?? filer.Slug,
            Kind: person is null ? "filer" : "person",
            DisplayName: person?.Name ?? filer.Name,
            FilerName: filer.Name);

    public static RelatedPersonDto ToRelatedPersonDto(Person p) =>
        new(p.Slug, p.Name, p.Role);

    private static decimal? CalcPerformanceVsAvgBuy(decimal? avgPricePaid, decimal? currentPrice) =>
        (avgPricePaid is > 0 && currentPrice.HasValue)
            ? (currentPrice.Value - avgPricePaid.Value) / avgPricePaid.Value * 100m
            : null;

    public static FilerSectorDto ToSectorDto(FilerSector s) =>
        new(s.IndustryTitle, s.Weight, s.LastWeight, s.ChangeInWeight, s.Performance);

    public static FilerHoldingDto ToHoldingDto(FilerHolding h)
    {
        var currentPrice = h.Stock?.Quote?.Price;
        var currentValueUsd = currentPrice.HasValue ? currentPrice.Value * h.Shares : (decimal?)null;
        var performanceVsAvg = CalcPerformanceVsAvgBuy(h.AvgPricePaid, currentPrice);

        return new FilerHoldingDto(
            StockId: h.StockId,
            Ticker: h.Stock?.Ticker ?? h.Symbol,
            Symbol: h.Symbol,
            Cusip: h.Cusip,
            NameOfIssuer: h.NameOfIssuer,
            LogoUrl: h.Stock?.LogoUrl,
            Industry: h.Stock?.Industry,
            Sector: h.Stock?.Sector,
            CurrentPrice: currentPrice,
            Shares: h.Shares,
            SnapshotValueUsd: h.ValueUsd,
            CurrentValueUsd: currentValueUsd,
            WeightPct: h.WeightPct,
            LastWeightPct: h.LastWeightPct,
            ChangeInWeightPct: h.ChangeInWeightPct,
            AvgPricePaid: h.AvgPricePaid,
            PerformanceVsAvgBuy: performanceVsAvg,
            ReportedPrice: h.QuarterEndPrice,
            YearLow: h.Stock?.Quote?.YearLow,
            YearHigh: h.Stock?.Quote?.YearHigh,
            OwnershipPct: h.OwnershipPct,
            ChangeInOwnershipPct: h.ChangeInOwnershipPct,
            SharesDelta: h.SharesDelta,
            Action: h.Action,
            IsNew: h.IsNew,
            IsSoldOut: h.IsSoldOut,
            FirstAddedQuarter: h.FirstAddedQuarter,
            HoldingPeriodQuarters: h.HoldingPeriodQuarters,
            PutCallShare: h.PutCallShare);
    }

    public static FilerHoldingTransactionDto ToTransactionDto(FilerHolding h) =>
        new(h.Year, h.Quarter, h.Shares, h.SharesDelta, h.Action, h.ValueUsd, h.WeightPct, h.QuarterEndPrice);

    public static InvestorTransactionDto ToTransactionFeedDto(FilerHolding h) =>
        new(
            StockId: h.StockId,
            Ticker: h.Stock?.Ticker ?? h.Symbol,
            Symbol: h.Symbol,
            NameOfIssuer: h.NameOfIssuer,
            LogoUrl: h.Stock?.LogoUrl,
            Year: h.Year,
            Quarter: h.Quarter,
            Label: FormatQuarterLabel(h.Year, h.Quarter),
            Action: h.Action,
            SharesDelta: h.SharesDelta,
            Shares: h.Shares,
            WeightPct: h.WeightPct,
            ChangeInWeightPct: h.ChangeInWeightPct,
            ValueUsd: h.ValueUsd,
            IsNew: h.IsNew,
            IsSoldOut: h.IsSoldOut,
            PutCallShare: h.PutCallShare);

    public static FilerHoldingPositionDto ToPositionDto(FilerHolding h, decimal? currentPrice)
    {
        var currentValueUsd = currentPrice.HasValue ? currentPrice.Value * h.Shares : (decimal?)null;
        var performanceVsAvg = CalcPerformanceVsAvgBuy(h.AvgPricePaid, currentPrice);

        return new FilerHoldingPositionDto(
            Shares: h.Shares,
            SnapshotValueUsd: h.ValueUsd,
            CurrentValueUsd: currentValueUsd,
            WeightPct: h.WeightPct,
            LastWeightPct: h.LastWeightPct,
            ChangeInWeightPct: h.ChangeInWeightPct,
            AvgPricePaid: h.AvgPricePaid,
            PerformanceVsAvgBuy: performanceVsAvg,
            OwnershipPct: h.OwnershipPct,
            ChangeInOwnershipPct: h.ChangeInOwnershipPct,
            SharesDelta: h.SharesDelta,
            Action: h.Action,
            IsNew: h.IsNew,
            IsSoldOut: h.IsSoldOut,
            FirstAddedQuarter: h.FirstAddedQuarter,
            HoldingPeriodQuarters: h.HoldingPeriodQuarters,
            PutCallShare: h.PutCallShare);
    }
}
